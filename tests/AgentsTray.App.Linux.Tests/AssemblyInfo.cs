using System.Runtime.Versioning;

// The head under test is marked Linux-only; its D-Bus layer is plain managed code, so the tests run anywhere.
[assembly: SupportedOSPlatform("linux")]