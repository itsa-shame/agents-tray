package app.agentstray.launcher;

import com.intellij.ide.AppLifecycleListener;

import java.util.List;

/** Starts watching the tray's launch requests once the IDE's first frame is up, and stops when it closes. */
public final class LauncherStartup implements AppLifecycleListener {
    @Override
    public void appFrameCreated(List<String> commandLineArgs) {
        RequestWatcher.instance().start();
    }

    @Override
    public void appWillBeClosed(boolean isRestart) {
        RequestWatcher.instance().stop();
    }
}
