# common

What the backend and the clients share: Transport (the local channels), Protocol (the backend's API, its JSON
serialization and JSON-RPC connection) and Client (the C# client that starts the backend and talks to it), with
Protocol.Tests. Both solutions carry these projects: `backend/AgentsToolkit.Backend.slnx` and
`frontend/AgentsToolkit.Frontend.slnx`.
