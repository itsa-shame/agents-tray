# Samples

The protocol's samples as the backend writes them: `Samples` in `common/AgentsToolkit.Protocol.Tests/Json/Samples.cs`.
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
      "user": "agents-toolkit",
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
  "hiddenFolders": [
    "/home/user/Downloads"
  ],
  "telemetry": [
    "codex-analytics"
  ],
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
      "cwd": "/home/agents-toolkit/projects/importer",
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
  "stopAction": "closeWindow",
  "agentTokens": [
    {
      "id": "00000000000000000000000000000001",
      "name": "Work",
      "allowed": {
        "open": true,
        "headless": true,
        "send": true
      },
      "subscriptions": [
        "work",
        "codex-team"
      ],
      "skill": true
    },
    {
      "id": "00000000000000000000000000000002",
      "name": "Review",
      "allowed": {
        "open": false,
        "headless": true,
        "send": false
      },
      "subscriptions": [],
      "skill": false
    }
  ],
  "sharedMemory": false,
  "browsers": [
    {
      "accountId": "work",
      "profile": {
        "browser": "chrome",
        "folder": "Profile 2"
      }
    }
  ]
}
```

## `browsers`: [BrowserInventory](types.md#browserinventory)

```json
{
  "browsers": [
    {
      "browser": "chrome",
      "profiles": [
        {
          "folder": "Default",
          "name": "Personal",
          "hasClaudeExtension": false
        },
        {
          "folder": "Profile 2",
          "name": "Work",
          "hasClaudeExtension": true
        }
      ]
    }
  ]
}
```

## `newProfile`: [NewBrowserProfile](types.md#newbrowserprofile)

```json
{
  "profile": {
    "browser": "edge",
    "folder": "AgentsToolkit-work"
  },
  "outcome": {
    "kind": "started"
  }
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
      "agent": "claude",
      "isMaster": true,
      "sharedMemory": true
    },
    {
      "id": "work",
      "name": "Work",
      "isMain": false,
      "createdAt": "2026-11-17T12:03:20+00:00",
      "agent": "claude",
      "isMaster": false,
      "sharedMemory": true
    },
    {
      "id": "codex",
      "name": "Main",
      "isMain": true,
      "createdAt": "2026-11-17T12:03:20+00:00",
      "agent": "codex",
      "isMaster": true,
      "sharedMemory": true
    },
    {
      "id": "codex-team",
      "name": "Team",
      "isMain": false,
      "createdAt": "2026-11-17T12:03:20+00:00",
      "agent": "claude",
      "isMaster": false,
      "sharedMemory": true
    },
    {
      "id": "main",
      "name": "Main",
      "isMain": true,
      "createdAt": "2026-11-17T12:03:20+00:00",
      "agent": "claude",
      "isMaster": true,
      "sharedMemory": true,
      "machineId": "build-server"
    },
    {
      "id": "codex",
      "name": "Main",
      "isMain": true,
      "createdAt": "2026-11-17T12:03:20+00:00",
      "agent": "codex",
      "isMaster": true,
      "sharedMemory": true,
      "machineId": "build-server"
    }
  ],
  "defaultAccountId": "work",
  "defaultCodexAccountId": "build-server/codex",
  "defaultAntigravityAccountId": "antigravity"
}
```

## `sync`: [SyncReport](types.md#syncreport): a sync with the master that replaced a rule, added a skill and removed the MCP servers

```json
{
  "changes": [
    {
      "itemKey": "claude-rules",
      "path": "rules/sql.md",
      "kind": "replaced"
    },
    {
      "itemKey": "claude-skills",
      "path": "skills/review/SKILL.md",
      "kind": "added"
    },
    {
      "itemKey": "claude-mcp",
      "path": ".claude.json › mcpServers",
      "kind": "removed"
    }
  ],
  "backupFolder": "/home/user/.local/share/AgentsToolkit/sync-backups/20261215-120000-claude-work",
  "items": []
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
    },
    {
      "pid": 41006,
      "sessionId": "00112233445566778899aabbccddeeff",
      "title": "Review the cache",
      "status": "busy",
      "cwd": "/home/user/Projects/site",
      "accountId": "codex",
      "startedAt": "2026-11-17T12:01:20+00:00",
      "agent": "codex",
      "headless": true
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
  "plans": {
    "work": "Max"
  },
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
      "plans": {
        "team": ""
      },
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
    "kind": "appMissing",
    "appId": "wezterm"
  },
  {
    "kind": "helperMissing",
    "appId": "rider",
    "name": "Rider 2026.3"
  },
  {
    "kind": "failed",
    "error": "wt.exe not found"
  },
  {
    "kind": "folderNotMapped",
    "review": {
      "machineId": "build-server",
      "localFolder": "/home/user/Projects/site",
      "repository": true,
      "gitIgnores": [
        "bin/",
        "obj/",
        "*.log",
        ".env",
        "node_modules/"
      ],
      "ignores": [],
      "ignoredNow": [
        ".env",
        "bin/",
        "debug.log",
        "obj/",
        "src/web/node_modules/"
      ],
      "crlf": {
        "files": 4550,
        "uncommitted": false
      }
    }
  },
  {
    "kind": "accessNotGiven",
    "offer": {
      "machineId": "build-box",
      "servers": [
        {
          "name": "docs",
          "hasSecrets": false
        },
        {
          "name": "tracker",
          "hasSecrets": true
        }
      ],
      "guides": 4,
      "memory": true,
      "agentSessions": true,
      "last": {
        "servers": [
          "docs"
        ],
        "guides": true,
        "memory": false,
        "agentSessions": true
      }
    }
  }
]
```

## `untyped`: [UntypedPrompt](types.md#untypedprompt)

```json
{
  "agent": "codex",
  "accountId": "codex",
  "folder": "/home/user/Projects/site",
  "outcome": "notTyped",
  "prompt": "Fix the\nlogin page",
  "machineId": "build-server"
}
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
  "stop": "closeWindow",
  "hidden": [
    "/tmp"
  ],
  "telemetry": [
    "claude-error-reports"
  ]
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
        "user": "agents-toolkit",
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
        "user": "agents-toolkit",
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
    "hiddenFolders": [
      "/home/user/Downloads"
    ],
    "telemetry": [
      "codex-analytics"
    ],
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
        "cwd": "/home/agents-toolkit/projects/importer",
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
    "stopAction": "closeWindow",
    "agentTokens": [
      {
        "id": "00000000000000000000000000000001",
        "name": "Work",
        "allowed": {
          "open": true,
          "headless": true,
          "send": true
        },
        "subscriptions": [
          "work",
          "codex-team"
        ],
        "skill": true
      },
      {
        "id": "00000000000000000000000000000002",
        "name": "Review",
        "allowed": {
          "open": false,
          "headless": true,
          "send": false
        },
        "subscriptions": [],
        "skill": false
      }
    ],
    "sharedMemory": false,
    "browsers": [
      {
        "accountId": "work",
        "profile": {
          "browser": "chrome",
          "folder": "Profile 2"
        }
      }
    ]
  },
  "accounts": {
    "accounts": [
      {
        "id": "main",
        "name": "Main",
        "isMain": true,
        "createdAt": "2026-11-17T12:03:20+00:00",
        "agent": "claude",
        "isMaster": true,
        "sharedMemory": true
      },
      {
        "id": "work",
        "name": "Work",
        "isMain": false,
        "createdAt": "2026-11-17T12:03:20+00:00",
        "agent": "claude",
        "isMaster": false,
        "sharedMemory": true
      },
      {
        "id": "codex",
        "name": "Main",
        "isMain": true,
        "createdAt": "2026-11-17T12:03:20+00:00",
        "agent": "codex",
        "isMaster": true,
        "sharedMemory": true
      },
      {
        "id": "codex-team",
        "name": "Team",
        "isMain": false,
        "createdAt": "2026-11-17T12:03:20+00:00",
        "agent": "claude",
        "isMaster": false,
        "sharedMemory": true
      },
      {
        "id": "main",
        "name": "Main",
        "isMain": true,
        "createdAt": "2026-11-17T12:03:20+00:00",
        "agent": "claude",
        "isMaster": true,
        "sharedMemory": true,
        "machineId": "build-server"
      },
      {
        "id": "codex",
        "name": "Main",
        "isMain": true,
        "createdAt": "2026-11-17T12:03:20+00:00",
        "agent": "codex",
        "isMaster": true,
        "sharedMemory": true,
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
      "fileName": "/home/agents-toolkit/.local/lib/agents-toolkit/current/agents-toolkit-cli",
      "arguments": [
        "run",
        "--agent",
        "codex",
        "--sign-in",
        "--device-auth"
      ],
      "environment": {
        "PATH": "/home/agents-toolkit/.local/bin:/usr/local/bin:/usr/bin:/bin"
      },
      "workingDirectory": "/home/agents-toolkit"
    }
  },
  {
    "refusal": {
      "kind": "cliMissing",
      "path": "/home/agents-toolkit/.local/lib/agents-toolkit/current/agents-toolkit-cli"
    }
  }
]
```

## `folders`: [FolderState](types.md#folderstate)[]: in step with a conflict, a diverged branch and a scan problem; a first pass; paused; waiting for the download

```json
[
  {
    "machineId": "build-server",
    "localFolder": "/home/user/Projects/site",
    "serverFolder": "/home/agents-toolkit/projects/site-0a1b2c3d",
    "activity": "inStep",
    "conflicts": [
      {
        "path": "src/app.ts",
        "kind": "bothChanged",
        "local": {
          "kind": "file",
          "digest": "47be03a07b8950c3fc4ca93b481864c3d057feca",
          "executable": false
        },
        "server": {
          "kind": "file",
          "digest": "4109cd55648a7c246d28a0bc9e174934726b924d",
          "executable": false
        }
      },
      {
        "path": "assets",
        "kind": "kindsDiffer",
        "local": {
          "kind": "directory",
          "executable": false
        },
        "server": {
          "kind": "file",
          "digest": "3c4cda9c64ed835e37ef73d05b6be16d0d1582a9",
          "executable": true
        }
      }
    ],
    "problems": [
      {
        "kind": "diverged",
        "detail": "refs/heads/main moved on both sides",
        "ref": "refs/heads/main",
        "local": "8fc5375e3409002ab49ac79ce5493ab2c5eaa8d3",
        "server": "03ee9c60bb070a3efcc0e9c3cb8b2e2f16edcdf9"
      },
      {
        "kind": "scan",
        "detail": "invalid symbolic link: target is absolute",
        "path": "link-abs"
      }
    ],
    "gitIgnores": [
      "bin/",
      "obj/",
      "*.log",
      ".env",
      "node_modules/"
    ],
    "ignores": [
      "!/.env.example"
    ],
    "lineEndings": "crlf",
    "repository": true,
    "exchangedAt": "2026-11-17T12:03:20+00:00",
    "syncedAt": "2026-11-17T12:00:20+00:00",
    "syncedFrom": "server",
    "historyMovedAt": "2026-11-17T10:03:20+00:00",
    "historyMovedFrom": "local"
  },
  {
    "machineId": "build-server",
    "localFolder": "/home/user/Projects/shop-api",
    "serverFolder": "/home/agents-toolkit/projects/shop-api-9f8e7d6c",
    "activity": "firstPass",
    "progress": {
      "files": 6000,
      "bytes": 925575213,
      "totalFiles": 30002,
      "totalBytes": 1101000000
    },
    "conflicts": [],
    "problems": [],
    "gitIgnores": [
      "bin/",
      "obj/",
      "*.log",
      ".env",
      "node_modules/"
    ],
    "ignores": [],
    "lineEndings": "none",
    "repository": true
  },
  {
    "machineId": "build-server",
    "localFolder": "/home/user/notes",
    "serverFolder": "/home/agents-toolkit/projects/notes-12345678",
    "activity": "paused",
    "conflicts": [],
    "problems": [
      {
        "kind": "connection",
        "detail": "beta polling error: unable to receive poll response: unable to read message length: unexpected EOF"
      }
    ],
    "gitIgnores": [],
    "ignores": [
      "node_modules/",
      "bin/",
      "obj/",
      "target/",
      "build/",
      "dist/",
      "out/",
      ".gradle/",
      ".next/",
      ".cache/",
      "__pycache__/",
      "*.pyc",
      ".venv/",
      "venv/",
      ".idea/",
      ".vs/",
      "*.swp",
      ".DS_Store",
      "Thumbs.db",
      "desktop.ini",
      ".env",
      ".env.*"
    ],
    "lineEndings": "none",
    "repository": false
  },
  {
    "machineId": "build-server",
    "localFolder": "/home/user/Projects/tools",
    "serverFolder": "/home/agents-toolkit/projects/tools-a1b2c3d4",
    "activity": "preparing",
    "preparing": "download",
    "progress": {
      "files": 0,
      "bytes": 41000000,
      "totalBytes": 102386176
    },
    "conflicts": [],
    "problems": [],
    "gitIgnores": [],
    "ignores": [],
    "lineEndings": "none",
    "repository": true
  }
]
```

## `memory`: [MemoryInfo](types.md#memoryinfo): the download under way; running, as `memory.info` measured it; failed

```json
[
  {
    "version": "3.7.5",
    "enabled": true,
    "state": "downloading",
    "installed": false,
    "executable": "C:\\Users\\user\\AppData\\Local\\AgentsToolkit\\memory\\3.7.5\\ai-memory.exe",
    "dataFolder": "C:\\Users\\user\\AppData\\Local\\AgentsToolkit\\memory\\data",
    "downloadedBytes": 12582912,
    "downloadBytes": 30041099
  },
  {
    "version": "3.7.5",
    "enabled": true,
    "state": "running",
    "installed": true,
    "executable": "/home/user/.local/share/AgentsToolkit/memory/3.7.5/ai-memory",
    "dataFolder": "/home/user/.local/share/AgentsToolkit/memory/data",
    "url": "http://127.0.0.1:49374",
    "dataBytes": 1048576
  },
  {
    "version": "3.7.5",
    "enabled": true,
    "state": "failed",
    "installed": false,
    "executable": "/home/user/.local/share/AgentsToolkit/memory/3.7.5/ai-memory",
    "dataFolder": "/home/user/.local/share/AgentsToolkit/memory/data",
    "problem": "hashMismatch",
    "error": "ai-memory-linux-x86_64.tar.gz.part has SHA-256 00ff, not the pinned e957"
  }
]
```

## `machineMemory`: [MachineMemory](types.md#machinememory): a server with the build and the link, the store answering there

```json
{
  "version": "3.7.5",
  "connected": true,
  "reachable": true,
  "archive": "ai-memory-linux-x86_64.tar.gz"
}
```

## `memoryImport`: [MemoryImportGroup](types.md#memoryimportgroup)[] as `memory.importPreview` answers; [MemoryImportResult](types.md#memoryimportresult) of an import the store took all but one note of

```json
[
  [
    { "agent": "claude", "project": "acme-site", "type": "feedback", "notes": 3, "new": 2 },
    { "agent": "claude", "project": "acme-site", "type": "project", "notes": 5, "new": 0 },
    { "agent": "codex", "project": "_global", "type": "handbook", "notes": 1, "new": 1 }
  ],
  {
    "written": 2,
    "unchanged": 3,
    "failed": 1,
    "error": "page body exceeds the size limit"
  }
]
```

## `mutagen`: [MutagenInfo](types.md#mutageninfo): in place with its daemon; a session in step, one receiving on the server, one no mapping owns

```json
{
  "version": "0.18.1",
  "installed": true,
  "executable": "/home/user/.local/share/AgentsToolkit/mutagen/0.18.1/mutagen",
  "dataFolder": "/home/user/.local/share/AgentsToolkit/mutagen/data",
  "daemonRunning": true,
  "sessions": [
    {
      "name": "agents-toolkit-site",
      "identifier": "sync_GrmJ9cPQ4Tn2xVb7Lk0aWz5uYe3dHf8sRi6oMq1C",
      "status": "watching",
      "machineId": "build-server",
      "localFolder": "/home/user/Projects/site",
      "paused": false,
      "serverConnected": true,
      "successfulCycles": 42,
      "conflicts": 2,
      "localFiles": 1204,
      "localBytes": 18402117,
      "serverFiles": 1204,
      "serverBytes": 18402117
    },
    {
      "name": "agents-toolkit-shop-api",
      "identifier": "sync_Xp2Lw8Qe5Rt1Yu4Io7Pa0Sd3Fg6Hj9Kz2Xc5Vb8N",
      "status": "staging-beta",
      "machineId": "build-server",
      "localFolder": "/home/user/Projects/shop-api",
      "paused": false,
      "serverConnected": true,
      "successfulCycles": 0,
      "conflicts": 0,
      "localFiles": 30002,
      "localBytes": 1101000000,
      "serverFiles": 6000,
      "serverBytes": 925575213
    },
    {
      "name": "agents-toolkit-old",
      "identifier": "sync_Aa1Bb2Cc3Dd4Ee5Ff6Gg7Hh8Ii9Jj0Kk1Ll2Mm3N",
      "status": "halted-on-root-deletion",
      "paused": true,
      "serverConnected": false,
      "successfulCycles": 7,
      "conflicts": 0,
      "localFiles": 0,
      "localBytes": 0,
      "serverFiles": 0,
      "serverBytes": 0,
      "lastError": "root deleted"
    }
  ]
}
```

## `foldersChange`: [FoldersChange](types.md#folderschange)

```json
{
  "folders": [
    {
      "machineId": "build-server",
      "localFolder": "/home/user/Projects/site",
      "serverFolder": "/home/agents-toolkit/projects/site-0a1b2c3d",
      "activity": "inStep",
      "conflicts": [
        {
          "path": "src/app.ts",
          "kind": "bothChanged",
          "local": {
            "kind": "file",
            "digest": "47be03a07b8950c3fc4ca93b481864c3d057feca",
            "executable": false
          },
          "server": {
            "kind": "file",
            "digest": "4109cd55648a7c246d28a0bc9e174934726b924d",
            "executable": false
          }
        },
        {
          "path": "assets",
          "kind": "kindsDiffer",
          "local": {
            "kind": "directory",
            "executable": false
          },
          "server": {
            "kind": "file",
            "digest": "3c4cda9c64ed835e37ef73d05b6be16d0d1582a9",
            "executable": true
          }
        }
      ],
      "problems": [
        {
          "kind": "diverged",
          "detail": "refs/heads/main moved on both sides",
          "ref": "refs/heads/main",
          "local": "8fc5375e3409002ab49ac79ce5493ab2c5eaa8d3",
          "server": "03ee9c60bb070a3efcc0e9c3cb8b2e2f16edcdf9"
        },
        {
          "kind": "scan",
          "detail": "invalid symbolic link: target is absolute",
          "path": "link-abs"
        }
      ],
      "gitIgnores": [
        "bin/",
        "obj/",
        "*.log",
        ".env",
        "node_modules/"
      ],
      "ignores": [
        "!/.env.example"
      ],
      "lineEndings": "crlf",
      "repository": true,
      "exchangedAt": "2026-11-17T12:03:20+00:00",
      "syncedAt": "2026-11-17T12:00:20+00:00",
      "syncedFrom": "server",
      "historyMovedAt": "2026-11-17T10:03:20+00:00",
      "historyMovedFrom": "local"
    },
    {
      "machineId": "build-server",
      "localFolder": "/home/user/Projects/shop-api",
      "serverFolder": "/home/agents-toolkit/projects/shop-api-9f8e7d6c",
      "activity": "firstPass",
      "progress": {
        "files": 6000,
        "bytes": 925575213,
        "totalFiles": 30002,
        "totalBytes": 1101000000
      },
      "conflicts": [],
      "problems": [],
      "gitIgnores": [
        "bin/",
        "obj/",
        "*.log",
        ".env",
        "node_modules/"
      ],
      "ignores": [],
      "lineEndings": "none",
      "repository": true
    },
    {
      "machineId": "build-server",
      "localFolder": "/home/user/notes",
      "serverFolder": "/home/agents-toolkit/projects/notes-12345678",
      "activity": "paused",
      "conflicts": [],
      "problems": [
        {
          "kind": "connection",
          "detail": "beta polling error: unable to receive poll response: unable to read message length: unexpected EOF"
        }
      ],
      "gitIgnores": [],
      "ignores": [
        "node_modules/",
        "bin/",
        "obj/",
        "target/",
        "build/",
        "dist/",
        "out/",
        ".gradle/",
        ".next/",
        ".cache/",
        "__pycache__/",
        "*.pyc",
        ".venv/",
        "venv/",
        ".idea/",
        ".vs/",
        "*.swp",
        ".DS_Store",
        "Thumbs.db",
        "desktop.ini",
        ".env",
        ".env.*"
      ],
      "lineEndings": "none",
      "repository": false
    },
    {
      "machineId": "build-server",
      "localFolder": "/home/user/Projects/tools",
      "serverFolder": "/home/agents-toolkit/projects/tools-a1b2c3d4",
      "activity": "preparing",
      "preparing": "download",
      "progress": {
        "files": 0,
        "bytes": 41000000,
        "totalBytes": 102386176
      },
      "conflicts": [],
      "problems": [],
      "gitIgnores": [],
      "ignores": [],
      "lineEndings": "none",
      "repository": true
    }
  ]
}
```

## `folderReview`: [FolderReview](types.md#folderreview): a repository with git's rules and a CRLF working tree

```json
{
  "machineId": "build-server",
  "localFolder": "/home/user/Projects/site",
  "repository": true,
  "gitIgnores": [
    "bin/",
    "obj/",
    "*.log",
    ".env",
    "node_modules/"
  ],
  "ignores": [],
  "ignoredNow": [
    ".env",
    "bin/",
    "debug.log",
    "obj/",
    "src/web/node_modules/"
  ],
  "crlf": {
    "files": 4550,
    "uncommitted": false
  }
}
```

## `folderMapOutcomes`: every case of [FolderMapOutcome](types.md#foldermapoutcome)

```json
[
  {
    "kind": "review",
    "folder": {
      "machineId": "build-server",
      "localFolder": "/home/user/Projects/site",
      "repository": true,
      "gitIgnores": [
        "bin/",
        "obj/",
        "*.log",
        ".env",
        "node_modules/"
      ],
      "ignores": [],
      "ignoredNow": [
        ".env",
        "bin/",
        "debug.log",
        "obj/",
        "src/web/node_modules/"
      ],
      "crlf": {
        "files": 4550,
        "uncommitted": false
      }
    }
  },
  {
    "kind": "mapped",
    "folder": {
      "machineId": "build-server",
      "localFolder": "/home/user/Projects/shop-api",
      "serverFolder": "/home/agents-toolkit/projects/shop-api-9f8e7d6c",
      "activity": "firstPass",
      "progress": {
        "files": 6000,
        "bytes": 925575213,
        "totalFiles": 30002,
        "totalBytes": 1101000000
      },
      "conflicts": [],
      "problems": [],
      "gitIgnores": [
        "bin/",
        "obj/",
        "*.log",
        ".env",
        "node_modules/"
      ],
      "ignores": [],
      "lineEndings": "none",
      "repository": true
    }
  },
  {
    "kind": "refused",
    "reason": "uncommittedChanges",
    "detail": " M README.md"
  }
]
```

## `folderAnswers`: [FolderAnswers](types.md#folderanswers)

```json
{
  "ignores": [
    "!/.env.example"
  ],
  "lineEndings": "crlf"
}
```

## `folderResolutions`: [FolderResolution](types.md#folderresolution): a file kept as this computer's, a branch kept as the server's

```json
[
  {
    "keep": "local",
    "path": "src/app.ts"
  },
  {
    "keep": "server",
    "ref": "refs/heads/main"
  }
]
```

## `copySetup`: [CopySetup](types.md#copysetup)

```json
{
  "repository": true,
  "lineEndings": "crlf",
  "userName": "Test User",
  "userEmail": "user@example.com"
}
```

## `copyRefs`: [CopyRefs](types.md#copyrefs): HEAD on main, and a rebase open

```json
[
  {
    "refs": {
      "HEAD": "ref:refs/heads/main",
      "refs/heads/main": "03ee9c60bb070a3efcc0e9c3cb8b2e2f16edcdf9",
      "refs/tags/v1": "6f810416d9e5fc4fd5e18431146f8b3c5a2056ba"
    }
  },
  {
    "refs": {
      "HEAD": "8fc5375e3409002ab49ac79ce5493ab2c5eaa8d3"
    },
    "busy": "rebase-merge"
  }
]
```

## `refMoves`: [RefMove](types.md#refmove)[]: a branch moved, a tag deleted, HEAD switched

```json
[
  {
    "ref": "refs/heads/main",
    "from": "03ee9c60bb070a3efcc0e9c3cb8b2e2f16edcdf9",
    "to": "8fc5375e3409002ab49ac79ce5493ab2c5eaa8d3"
  },
  {
    "ref": "refs/tags/v1",
    "from": "6f810416d9e5fc4fd5e18431146f8b3c5a2056ba"
  },
  {
    "ref": "HEAD",
    "from": "ref:refs/heads/main",
    "to": "ref:refs/heads/feature"
  }
]
```

## `refMovesOutcome`: [RefMovesOutcome](types.md#refmovesoutcome)

```json
{
  "moved": [
    "refs/heads/main",
    "HEAD"
  ],
  "refused": [
    "refs/tags/v1"
  ]
}
```
