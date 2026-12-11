# Samples

The protocol's samples as the backend writes them: `Samples` in `common/AgentsTray.Protocol.Tests/Json/Samples.cs`.
The clients' tests read the same JSON (`frontend/linux/tests/fixtures/protocol.json`, `frontend/macos/Tests/Fixtures/`);
a change to a sample changes them by hand, in the same change.

## `machines`: [Machine](types.md#machine)[]

```json
[
  {
    "id": "local",
    "name": "workstation"
  },
  {
    "id": "build-server",
    "name": "Build server",
    "endpoint": {
      "address": "203.0.113.10",
      "port": 22,
      "user": "agents-tray",
      "identityFile": "/home/user/.ssh/id_ed25519"
    },
    "knownBuild": "0.10.0+0123456789abcdef"
  }
]
```

## `config`: [AppConfig](types.md#appconfig)

```json
{
  "language": "ru",
  "home": "/home/user",
  "terminal": "newWindow",
  "terminalApp": "kitty",
  "defaultAgent": "codex",
  "pinnedFolder": "/home/user/Projects/site",
  "lastFolder": "/home/user/Projects/shop-api",
  "hotkeys": {
    "toggleCard": {
      "modifiers": "win, alt",
      "key": "A"
    }
  },
  "subscriptionView": "twoRows",
  "tiles": {
    "main": {
      "hidden": true,
      "color": "none"
    },
    "work": {
      "hidden": false,
      "color": "teal"
    }
  },
  "history": {
    "pinned": [
      "/home/user/Projects/site"
    ],
    "hidden": [
      "/tmp/scratch"
    ]
  },
  "pinnedSessions": [
    {
      "id": "11111111-2222-4333-8444-555555555568",
      "agent": "claude",
      "title": "Release notes",
      "cwd": "/home/user/Projects/docs",
      "lastActivity": "2026-11-17T12:03:20+00:00"
    }
  ],
  "versions": {
    "claude": {
      "install": "/home/user/.local/bin/claude",
      "pinned": "2.1.330"
    }
  },
  "launchConfigs": {
    "claude": {
      "items": [
        {
          "id": "plan",
          "name": "Plan",
          "arguments": [
            {
              "flag": "--permission-mode",
              "value": "plan"
            }
          ],
          "environment": [
            {
              "name": "MAX_THINKING_TOKENS",
              "value": "16000"
            }
          ]
        }
      ],
      "defaultId": "plan",
      "subscriptions": {
        "work": "plan"
      }
    },
    "codex": {
      "items": [
        {
          "id": "read-only",
          "name": "Read-only",
          "arguments": [
            {
              "flag": "--sandbox",
              "value": "read-only"
            },
            {
              "flag": "--ask-for-approval",
              "value": "on-request"
            }
          ],
          "environment": []
        },
        {
          "id": "workspace-write",
          "name": "Workspace write",
          "arguments": [
            {
              "flag": "--sandbox",
              "value": "workspace-write"
            },
            {
              "flag": "--ask-for-approval",
              "value": "on-request"
            }
          ],
          "environment": []
        },
        {
          "id": "auto-review",
          "name": "Auto review",
          "arguments": [
            {
              "flag": "--sandbox",
              "value": "workspace-write"
            },
            {
              "flag": "--approve-for-me"
            }
          ],
          "environment": []
        },
        {
          "id": "web-search",
          "name": "Web search",
          "arguments": [
            {
              "flag": "--search"
            }
          ],
          "environment": []
        },
        {
          "id": "keep-scrollback",
          "name": "Keep scrollback",
          "arguments": [
            {
              "flag": "--no-alt-screen"
            }
          ],
          "environment": []
        },
        {
          "id": "full-access",
          "name": "Full access (sandboxed machine)",
          "arguments": [
            {
              "flag": "--dangerously-bypass-approvals-and-sandbox"
            }
          ],
          "environment": []
        }
      ],
      "subscriptions": {}
    },
    "antigravity": {
      "items": [
        {
          "id": "plan",
          "name": "Plan",
          "arguments": [
            {
              "flag": "--mode",
              "value": "plan"
            }
          ],
          "environment": []
        },
        {
          "id": "accept-edits",
          "name": "Accept edits",
          "arguments": [
            {
              "flag": "--mode",
              "value": "accept-edits"
            }
          ],
          "environment": []
        },
        {
          "id": "auto",
          "name": "Auto",
          "arguments": [
            {
              "flag": "--mode",
              "value": "auto"
            }
          ],
          "environment": []
        },
        {
          "id": "sandbox",
          "name": "Sandbox",
          "arguments": [
            {
              "flag": "--sandbox"
            }
          ],
          "environment": []
        },
        {
          "id": "remote-control",
          "name": "Remote Control",
          "arguments": [
            {
              "flag": "--remote-control"
            }
          ],
          "environment": []
        },
        {
          "id": "max-effort",
          "name": "Max effort",
          "arguments": [
            {
              "flag": "--effort",
              "value": "max"
            }
          ],
          "environment": []
        },
        {
          "id": "skip-permissions",
          "name": "Skip permissions",
          "arguments": [
            {
              "flag": "--dangerously-skip-permissions"
            }
          ],
          "environment": []
        }
      ],
      "subscriptions": {}
    }
  },
  "launchMethods": {
    "defaultId": "kitty",
    "subscriptions": [
      {
        "agent": "claude",
        "accountId": "work",
        "appId": "vscode"
      },
      {
        "agent": "codex",
        "accountId": "codex-team",
        "appId": "rider"
      }
    ]
  },
  "stopAction": "closeWindow"
}
```

## `accounts`: [AccountsState](types.md#accountsstate)

```json
{
  "accounts": [
    {
      "id": "main",
      "name": "Main",
      "isMain": true,
      "createdAt": "2026-11-17T12:03:20+00:00",
      "agent": "claude"
    },
    {
      "id": "work",
      "name": "Work",
      "isMain": false,
      "createdAt": "2026-11-17T12:03:20+00:00",
      "agent": "claude"
    },
    {
      "id": "codex",
      "name": "Main",
      "isMain": true,
      "createdAt": "2026-11-17T12:03:20+00:00",
      "agent": "codex"
    },
    {
      "id": "codex-team",
      "name": "Team",
      "isMain": false,
      "createdAt": "2026-11-17T12:03:20+00:00",
      "agent": "claude"
    },
    {
      "id": "main",
      "name": "Main",
      "isMain": true,
      "createdAt": "2026-11-17T12:03:20+00:00",
      "agent": "claude",
      "machineId": "build-server"
    }
  ],
  "defaultAccountId": "work",
  "defaultCodexAccountId": "codex",
  "defaultAntigravityAccountId": "antigravity"
}
```

## `sessions`: [SessionsSnapshot](types.md#sessionssnapshot)

```json
{
  "sessions": [
    {
      "pid": 41001,
      "sessionId": "11111111-2222-4333-8444-555555555551",
      "title": "Add dark mode",
      "status": "busy",
      "cwd": "/home/user/Projects/site",
      "accountId": "main",
      "contextPercent": 41,
      "usedTokens": 412000,
      "windowTokens": 1000000,
      "model": "claude-opus-5-5",
      "startedAt": "2026-11-17T11:53:20+00:00",
      "procStart": 133000000000,
      "agent": "claude"
    },
    {
      "pid": 41004,
      "sessionId": "11111111-2222-4333-8444-555555555554",
      "title": "Port the importer",
      "status": "waiting",
      "cwd": "/home/user/Projects/importer",
      "accountId": "codex",
      "startedAt": "2026-11-17T11:45:20+00:00",
      "agent": "codex",
      "machineId": "build-server"
    }
  ],
  "error": "one agent could not be read",
  "usage": {
    "main": {
      "accountId": "main",
      "windows": [
        {
          "window": "fiveHour",
          "state": {
            "percent": 34,
            "resetsAt": "2026-11-17T14:03:20+00:00",
            "isReset": false
          }
        },
        {
          "window": "weekly",
          "state": {
            "percent": 61,
            "isReset": true
          }
        }
      ],
      "observedAt": "2026-11-17T12:02:20+00:00",
      "plan": "Max 5x"
    }
  },
  "mainPlan": "Max 5x",
  "recent": [
    {
      "sessionId": "11111111-2222-4333-8444-555555555561",
      "title": "Migrate the build",
      "cwd": "/home/user/Projects/api",
      "lastActivity": "2026-11-17T10:03:20+00:00",
      "agent": "codex",
      "machineId": "build-server",
      "accountId": "codex-team",
      "promptText": "net10",
      "model": "gpt"
    }
  ],
  "recentFolders": [
    "/home/user/Projects/site"
  ],
  "detailed": true,
  "now": "2026-11-17T12:03:20+00:00",
  "installed": [
    "claude",
    "codex"
  ],
  "signedIn": [
    "claude"
  ]
}
```

## `install`: [AgentInstall](types.md#agentinstall)

```json
{
  "agent": "claude",
  "method": "native",
  "executable": "/home/user/.local/bin/claude",
  "version": "2.1.332",
  "keptVersions": [
    "2.1.332",
    "2.1.331"
  ],
  "packageId": "claude-code",
  "machineId": "build-server"
}
```

## `versions`: [VersionsSnapshot](types.md#versionssnapshot)

```json
{
  "installs": [
    {
      "agent": "claude",
      "installs": [
        {
          "agent": "claude",
          "method": "native",
          "executable": "/home/user/.local/bin/claude",
          "version": "2.1.332",
          "keptVersions": [
            "2.1.332",
            "2.1.331"
          ],
          "packageId": "claude-code",
          "machineId": "build-server"
        }
      ],
      "onPath": "/home/user/.local/bin/claude",
      "daemonVersion": "1.0.0",
      "machineId": "build-server"
    }
  ],
  "freezes": {
    "claude": {
      "isFrozen": true,
      "places": [
        "/home/user/.claude/settings.json"
      ]
    }
  }
}
```

## `feed`: [AgentFeed](types.md#agentfeed)

```json
{
  "agent": "claude",
  "list": {
    "versions": [
      "2.1.332",
      "2.1.331"
    ],
    "latest": "2.1.332",
    "stable": "2.1.326"
  },
  "fetchedAt": "2026-11-17T12:03:20+00:00"
}
```

## `plans`: every case of [SwitchPlan](types.md#switchplan)

```json
[
  {
    "kind": "run",
    "spec": {
      "fileName": "/usr/bin/npm",
      "arguments": [
        "install",
        "-g",
        "x@1"
      ],
      "environment": {
        "NPM_CONFIG_PREFIX": "/home/user/.npm",
        "REMOVED": null
      },
      "workingDirectory": "/home/user"
    }
  },
  {
    "kind": "replaceAgy",
    "executable": "/home/user/.local/bin/agy"
  },
  {
    "kind": "removeFiles",
    "paths": [
      "/home/user/.local/bin/claude"
    ]
  },
  {
    "kind": "unsupported",
    "reason": "toolMissing",
    "tool": "npm"
  }
]
```

## `outcomes`: every case of [LaunchOutcome](types.md#launchoutcome)

```json
[
  {
    "kind": "started",
    "launchId": "0123456789abcdef0123456789abcdef"
  },
  {
    "kind": "folderMissing",
    "folder": "/gone"
  },
  {
    "kind": "cliMissing",
    "path": "/cli"
  },
  {
    "kind": "agentNotFound",
    "agent": "codex",
    "command": "codex"
  },
  {
    "kind": "claudeNotFound"
  },
  {
    "kind": "failed",
    "error": "wt.exe not found"
  }
]
```

## `silence`: [HelperSilence](types.md#helpersilence)

```json
{
  "appId": "rider",
  "folder": "/home/user/Projects/site",
  "launch": "0123456789abcdef0123456789abcdef"
}
```

## `settled`: [LaunchSettled](types.md#launchsettled)

```json
{
  "launch": "0123456789abcdef0123456789abcdef",
  "settlement": "opened"
}
```

## `stopOutcomes`: every case of [SessionStopOutcome](types.md#sessionstopoutcome)

```json
[
  {
    "kind": "notRunning"
  },
  {
    "kind": "stopped",
    "ended": 2,
    "started": 3
  },
  {
    "kind": "failed",
    "error": "denied"
  }
]
```

## `focusOutcomes`: [SessionFocusOutcome](types.md#sessionfocusoutcome), handled and not

```json
[
  {
    "handled": true,
    "window": 2753736
  },
  {
    "handled": false
  }
]
```

## `draft`: [SettingsDraft](types.md#settingsdraft)

```json
{
  "language": "en",
  "default": {
    "id": "work",
    "agent": "claude"
  },
  "folder": {},
  "terminal": "newWindow",
  "hotkeys": {},
  "view": {
    "mode": "twoRows"
  },
  "tiles": {
    "work": {
      "hidden": true,
      "color": "none"
    }
  },
  "history": {
    "pinned": [
      "/x"
    ],
    "hidden": []
  },
  "versions": {
    "installs": {
      "claude": "/c"
    },
    "freezes": {
      "codex": true
    }
  },
  "launch": {},
  "terminalApp": {
    "app": "alacritty"
  },
  "methods": {
    "defaultId": "vscode",
    "subscriptions": [
      {
        "agent": "claude",
        "accountId": "work",
        "appId": "foot"
      }
    ]
  },
  "stop": "closeWindow"
}
```
