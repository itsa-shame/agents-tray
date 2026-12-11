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
    "knownBuild": "0.10.0+0123456789abcdef",
    "connection": {
      "state": "unreachable",
      "since": "2026-11-17T12:00:20+00:00",
      "problem": "unreachable",
      "detail": "ssh: connect to host 203.0.113.10 port 22: Connection timed out",
      "retryAt": "2026-11-17T12:03:50+00:00"
    }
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
    "build-server/main": {
      "hidden": false,
      "color": "blue"
    },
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
    },
    {
      "id": "11111111-2222-4333-8444-555555555569",
      "agent": "codex",
      "accountId": "codex",
      "title": "Port the importer",
      "cwd": "/home/agents-tray/projects/importer",
      "lastActivity": "2026-11-17T11:03:20+00:00",
      "machineId": "build-server"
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
        "accountId": "build-server/main",
        "appId": "foot"
      },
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
    },
    {
      "id": "codex",
      "name": "Main",
      "isMain": true,
      "createdAt": "2026-11-17T12:03:20+00:00",
      "agent": "codex",
      "machineId": "build-server"
    }
  ],
  "defaultAccountId": "work",
  "defaultCodexAccountId": "build-server/codex",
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
      "machineId": "build-server",
      "launch": "0123456789abcdef0123456789abcdef",
      "detached": true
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
    },
    "build-server/codex": {
      "accountId": "codex",
      "windows": [
        {
          "window": "fiveHour",
          "state": {
            "percent": 12,
            "resetsAt": "2026-11-17T16:03:20+00:00",
            "isReset": false
          }
        },
        {
          "window": "weekly",
          "state": {
            "percent": 30,
            "resetsAt": "2026-11-22T12:03:20+00:00",
            "isReset": false
          }
        }
      ],
      "observedAt": "2026-11-17T11:59:20+00:00",
      "plan": "Plus",
      "machineId": "build-server"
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
  ],
  "servers": [
    {
      "machineId": "build-server",
      "readAt": "2026-11-17T12:03:15+00:00",
      "installed": [
        "claude",
        "codex"
      ],
      "signedIn": [
        "codex"
      ],
      "mainPlan": "Pro",
      "stale": true
    }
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

## `focusOutcomes`: [SessionFocusOutcome](types.md#sessionfocusoutcome), handled, not, and a server's session shown by a terminal here

```json
[
  {
    "handled": true,
    "window": 2753736
  },
  {
    "handled": false
  },
  {
    "handled": false,
    "localPid": 52010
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
    "build-server/main": {
      "hidden": false,
      "color": "green"
    },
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

## `hostKeys`: [HostKeyOffer](types.md#hostkeyoffer): a key offered for confirmation, and one that could not be read

```json
[
  {
    "address": "203.0.113.10",
    "port": 22,
    "trusted": false,
    "keyType": "ssh-ed25519",
    "fingerprint": "SHA256:/DOAfOBSserLRdHechm4uAN+e4kxyOV8/6OD+UxRuwc"
  },
  {
    "address": "203.0.113.11",
    "port": 2222,
    "trusted": false,
    "failure": {
      "reason": "unreachable",
      "detail": "ssh: connect to host 203.0.113.11 port 2222: Connection refused"
    }
  }
]
```

## `publicKeys`: [PublicKeyFile](types.md#publickeyfile)[]: one with its private key beside it, one an agent holds

```json
[
  {
    "path": "/home/user/.ssh/id_ed25519.pub",
    "type": "ssh-ed25519",
    "fingerprint": "SHA256:/DOAfOBSserLRdHechm4uAN+e4kxyOV8/6OD+UxRuwc",
    "comment": "user@workstation",
    "identityFile": "/home/user/.ssh/id_ed25519"
  },
  {
    "path": "/home/user/.ssh/agent.pub",
    "type": "ssh-ed25519",
    "fingerprint": "SHA256:0123456789abcdefghijklmnopqrstuvwxyzABCDE"
  }
]
```

## `logins`: [SetupLogin](types.md#setuplogin): a password, a key file with the sudo password, the user's SSH configuration

```json
[
  {
    "address": "203.0.113.10",
    "port": 22,
    "user": "admin",
    "auth": "password",
    "password": "correct horse battery staple"
  },
  {
    "address": "203.0.113.10",
    "port": 22,
    "user": "admin",
    "auth": "keyFile",
    "identityFile": "/home/user/.ssh/id_ed25519",
    "password": "correct horse battery staple"
  },
  {
    "address": "203.0.113.10",
    "port": 22,
    "user": "root",
    "auth": "sshConfig"
  }
]
```

## `probes`: [MachineProbe](types.md#machineprobe): a session on a server this install set up before, and a login sudo refused

```json
[
  {
    "session": "0123456789abcdef0123456789abcdef",
    "osId": "debian",
    "osVersion": "12",
    "osName": "Debian GNU/Linux 12 (bookworm)",
    "cpu": "x86_64",
    "architecture": "x64",
    "rootAccess": "sudoPassword",
    "freeMegabytes": 20480,
    "glibc": "2.36",
    "systemd": true,
    "missingPackages": [
      "tmux",
      "bubblewrap"
    ],
    "existing": {
      "kind": "older",
      "build": "0.9.0+0123456789abcdef",
      "userCreated": true,
      "packagesAdded": [
        "tmux",
        "git",
        "libevent-core-2.1-7"
      ]
    }
  },
  {
    "failure": {
      "reason": "notAllowed",
      "detail": "admin is not in the sudoers file.",
      "step": "probe"
    },
    "osId": "ubuntu",
    "osVersion": "24.04",
    "osName": "Ubuntu 24.04.3 LTS",
    "cpu": "aarch64",
    "architecture": "arm64",
    "freeMegabytes": 51200,
    "glibc": "2.39",
    "systemd": false,
    "missingPackages": []
  }
]
```

## `request`: [SetupRequest](types.md#setuprequest)

```json
{
  "name": "Build server",
  "publicKey": "/home/user/.ssh/id_ed25519.pub",
  "agents": [
    "claude",
    "codex",
    "antigravity"
  ]
}
```

## `clean`: [CleanData](types.md#cleandata): the sign-ins left unticked

```json
{
  "signIns": false,
  "transcripts": true,
  "projects": true
}
```

## `runOutcomes`: [MachineRunOutcome](types.md#machinerunoutcome): a setup that ended well, a clean that kept a package, a run that failed

```json
[
  {
    "machine": {
      "id": "build-server",
      "name": "Build server",
      "endpoint": {
        "address": "203.0.113.10",
        "port": 22,
        "user": "agents-tray",
        "identityFile": "/home/user/.ssh/id_ed25519"
      },
      "knownBuild": "0.10.0+0123456789abcdef"
    },
    "keptPackages": []
  },
  {
    "keptPackages": [
      "libssl3"
    ]
  },
  {
    "failure": {
      "reason": "stepFailed",
      "detail": "E: Unable to locate package tmux",
      "step": "packages"
    },
    "keptPackages": []
  }
]
```

## `progress`: [MachineProgress](types.md#machineprogress): a step's output, an agent's step done, linger unavailable, a failed check

```json
[
  {
    "run": "add-1",
    "step": "packages",
    "state": "running",
    "output": "Setting up tmux (3.3a-3) ..."
  },
  {
    "run": "add-1",
    "step": "agent",
    "state": "done",
    "agent": "codex"
  },
  {
    "run": "add-1",
    "step": "linger",
    "state": "unavailable"
  },
  {
    "run": "add-1",
    "step": "verify",
    "state": "failed",
    "failure": {
      "reason": "buildMismatch",
      "detail": "The server part is build 0.9.0+0123456789abcdef.",
      "step": "verify"
    }
  }
]
```

## `change`: [MachinesChange](types.md#machineschange)

```json
{
  "machines": [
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
      "knownBuild": "0.10.0+0123456789abcdef",
      "connection": {
        "state": "unreachable",
        "since": "2026-11-17T12:00:20+00:00",
        "problem": "unreachable",
        "detail": "ssh: connect to host 203.0.113.10 port 22: Connection timed out",
        "retryAt": "2026-11-17T12:03:50+00:00"
      }
    }
  ]
}
```

## `published`: [PublishedState](types.md#publishedstate) with a server's subscriptions and own settings

```json
{
  "config": {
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
      "build-server/main": {
        "hidden": false,
        "color": "blue"
      },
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
      },
      {
        "id": "11111111-2222-4333-8444-555555555569",
        "agent": "codex",
        "accountId": "codex",
        "title": "Port the importer",
        "cwd": "/home/agents-tray/projects/importer",
        "lastActivity": "2026-11-17T11:03:20+00:00",
        "machineId": "build-server"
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
          "accountId": "build-server/main",
          "appId": "foot"
        },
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
  },
  "accounts": {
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
      },
      {
        "id": "codex",
        "name": "Main",
        "isMain": true,
        "createdAt": "2026-11-17T12:03:20+00:00",
        "agent": "codex",
        "machineId": "build-server"
      }
    ],
    "defaultAccountId": "work",
    "defaultCodexAccountId": "build-server/codex",
    "defaultAntigravityAccountId": "antigravity"
  },
  "servers": [
    {
      "machineId": "build-server",
      "launchConfigs": {
        "codex": {
          "items": [
            {
              "id": "fast",
              "name": "Fast",
              "arguments": [
                {
                  "flag": "--model",
                  "value": "gpt-5-mini"
                }
              ],
              "environment": []
            }
          ],
          "subscriptions": {
            "codex": "fast"
          },
          "machineId": "build-server"
        }
      },
      "versions": {
        "codex": {
          "pinned": "0.172.0"
        }
      }
    }
  ]
}
```

## `commands`: [LaunchCommand](types.md#launchcommand): a server's sign-in command, and a refusal

```json
[
  {
    "spec": {
      "fileName": "/home/agents-tray/.local/lib/agents-tray/current/agents-tray-cli",
      "arguments": [
        "run",
        "--agent",
        "codex",
        "--sign-in",
        "--device-auth"
      ],
      "environment": {
        "PATH": "/home/agents-tray/.local/bin:/usr/local/bin:/usr/bin:/bin"
      },
      "workingDirectory": "/home/agents-tray"
    }
  },
  {
    "refusal": {
      "kind": "claudeNotFound"
    }
  }
]
```
