package app.agentstoolkit.record;

import burp.api.montoya.BurpExtension;
import burp.api.montoya.MontoyaApi;
import burp.api.montoya.http.message.HttpHeader;
import burp.api.montoya.http.message.requests.HttpRequest;
import burp.api.montoya.proxy.ProxyHttpRequestResponse;
import burp.api.montoya.proxy.websocket.BinaryMessageReceivedAction;
import burp.api.montoya.proxy.websocket.BinaryMessageToBeSentAction;
import burp.api.montoya.proxy.websocket.InterceptedBinaryMessage;
import burp.api.montoya.proxy.websocket.InterceptedTextMessage;
import burp.api.montoya.proxy.websocket.ProxyMessageHandler;
import burp.api.montoya.proxy.websocket.ProxyWebSocketCreation;
import burp.api.montoya.proxy.websocket.TextMessageReceivedAction;
import burp.api.montoya.proxy.websocket.TextMessageToBeSentAction;
import burp.api.montoya.websocket.Direction;

import java.io.IOException;
import java.nio.charset.StandardCharsets;
import java.nio.file.Files;
import java.nio.file.Path;
import java.nio.file.StandardOpenOption;
import java.time.Instant;
import java.util.ArrayList;
import java.util.Base64;
import java.util.HashSet;
import java.util.List;
import java.util.Set;
import java.util.concurrent.Executors;
import java.util.concurrent.ScheduledExecutorService;
import java.util.concurrent.TimeUnit;

/**
 * Record mode through Burp's proxy (docs/testing/harness): every HTTP exchange of the proxy's history (every 2 s and
 * at unload) and every WebSocket session the proxy passes is appended, raw, to a JSON-lines file — AGENTS_TOOLKIT_RECORD_RAW, else ~/agents-toolkit-recordings/raw-<time>.jsonl.
 * The file holds credentials: e2e's `pnpm record:import` scrubs it into a fixture, and it is deleted after.
 */
public final class AgentsToolkitRecorder implements BurpExtension {
    private final ScheduledExecutorService poller = Executors.newSingleThreadScheduledExecutor(task -> {
        Thread thread = new Thread(task, "agents-toolkit-recorder");
        thread.setDaemon(true);
        return thread;
    });
    private MontoyaApi api;
    private Path out;
    /** History indexes below this are written; at or above it, the ones in `written` are. */
    private int firstPending;
    private final Set<Integer> written = new HashSet<>();

    @Override
    public void initialize(MontoyaApi api) {
        this.api = api;
        api.extension().setName("Agents Toolkit recorder");
        String configured = System.getenv("AGENTS_TOOLKIT_RECORD_RAW");
        out = configured != null && !configured.isBlank()
            ? Path.of(configured)
            : Path.of(System.getProperty("user.home"), "agents-toolkit-recordings", "raw-" + Instant.now().toEpochMilli() + ".jsonl");
        api.logging().logToOutput("Agents Toolkit recorder: writing to " + out);
        // HTTP from the proxy's history, not a response handler: a streaming response (a model's SSE turn) passes
        // straight through to the client and only its stored copy in the history holds it ("Store streaming responses").
        poller.scheduleWithFixedDelay(this::writeNewHistory, 2, 2, TimeUnit.SECONDS);
        api.extension().registerUnloadingHandler(() -> {
            poller.shutdown();
            writeNewHistory();
        });
        api.proxy().registerWebSocketCreationHandler(this::onWebSocket);
    }

    /**
     * Appends the history's items that got their response since the last call. One that never gets a response (a
     * failed connection) is skipped and does not hold back the ones after it; the importer orders the lines by time.
     */
    private synchronized void writeNewHistory() {
        try {
            List<ProxyHttpRequestResponse> items = api.proxy().history();
            for (int index = firstPending; index < items.size(); index++) {
                ProxyHttpRequestResponse item = items.get(index);
                if (item.hasResponse() && written.add(index)) write(httpLine(item));
            }
            while (written.contains(firstPending)) written.remove(firstPending++);
        } catch (RuntimeException error) {
            api.logging().logToError("Agents Toolkit recorder: reading the proxy history failed: " + error);
        }
    }

    private String httpLine(ProxyHttpRequestResponse item) {
        return "{\"kind\":\"http\",\"time\":" + json(item.time().toInstant().toString())
            + ",\"request\":" + request(item.finalRequest())
            + ",\"response\":{\"status\":" + item.response().statusCode()
            + ",\"headers\":" + headers(item.response().headers())
            + ",\"body\":" + json(base64(item.response().body().getBytes())) + "}}";
    }

    private void onWebSocket(ProxyWebSocketCreation creation) {
        String upgrade = request(creation.upgradeRequest());
        String opened = Instant.now().toString();
        List<String> messages = new ArrayList<>();
        creation.proxyWebSocket().registerProxyMessageHandler(new ProxyMessageHandler() {
            private boolean closed;

            @Override
            public TextMessageReceivedAction handleTextMessageReceived(InterceptedTextMessage message) {
                add(message.direction(), "\"text\":" + json(message.payload()));
                return TextMessageReceivedAction.continueWith(message);
            }

            @Override
            public TextMessageToBeSentAction handleTextMessageToBeSent(InterceptedTextMessage message) {
                return TextMessageToBeSentAction.continueWith(message);
            }

            @Override
            public BinaryMessageReceivedAction handleBinaryMessageReceived(InterceptedBinaryMessage message) {
                add(message.direction(), "\"base64\":" + json(base64(message.payload().getBytes())));
                return BinaryMessageReceivedAction.continueWith(message);
            }

            @Override
            public BinaryMessageToBeSentAction handleBinaryMessageToBeSent(InterceptedBinaryMessage message) {
                return BinaryMessageToBeSentAction.continueWith(message);
            }

            /** Called once per side of the connection: the session is written on the first. */
            @Override
            public void onClose() {
                synchronized (messages) {
                    if (closed) return;
                    closed = true;
                    write("{\"kind\":\"websocket\",\"time\":" + json(opened) + ",\"request\":" + upgrade
                        + ",\"messages\":[" + String.join(",", messages) + "]}");
                }
            }

            private void add(Direction direction, String content) {
                String from = direction == Direction.CLIENT_TO_SERVER ? "agent" : "backend";
                synchronized (messages) {
                    messages.add("{\"from\":\"" + from + "\",\"time\":" + json(Instant.now().toString()) + "," + content + "}");
                }
            }
        });
    }

    private static String request(HttpRequest request) {
        return "{\"method\":" + json(request.method()) + ",\"url\":" + json(request.url())
            + ",\"headers\":" + headers(request.headers()) + ",\"body\":" + json(base64(request.body().getBytes())) + "}";
    }

    private static String headers(List<HttpHeader> headers) {
        List<String> pairs = new ArrayList<>();
        for (HttpHeader header : headers) pairs.add("[" + json(header.name()) + "," + json(header.value()) + "]");
        return "[" + String.join(",", pairs) + "]";
    }

    private synchronized void write(String line) {
        try {
            Files.createDirectories(out.getParent());
            Files.writeString(out, line + "\n", StandardCharsets.UTF_8, StandardOpenOption.CREATE, StandardOpenOption.APPEND);
        } catch (IOException error) {
            api.logging().logToError("Agents Toolkit recorder: could not write " + out + ": " + error.getMessage());
        }
    }

    private static String base64(byte[] bytes) {
        return Base64.getEncoder().encodeToString(bytes);
    }

    /** A JSON string literal. */
    private static String json(String value) {
        StringBuilder out = new StringBuilder("\"");
        for (char c : value.toCharArray()) {
            switch (c) {
                case '"' -> out.append("\\\"");
                case '\\' -> out.append("\\\\");
                case '\n' -> out.append("\\n");
                case '\r' -> out.append("\\r");
                case '\t' -> out.append("\\t");
                default -> {
                    if (c < 0x20) out.append(String.format("\\u%04x", (int) c));
                    else out.append(c);
                }
            }
        }
        return out.append('"').toString();
    }
}
