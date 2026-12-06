#!/bin/sh
# Builds the Burp extension (AgentsTrayRecorder.java) into build/agents-tray-recorder.jar against the Montoya API from
# Maven Central. Needs a JDK 21; scripts/build-burp-extension.mjs runs it in a throwaway eclipse-temurin container.
set -eu
cd "$(dirname "$0")"
version="${MONTOYA_VERSION:-2026.2}"
mkdir -p build/classes
api="build/montoya-api-$version.jar"
[ -f "$api" ] || curl -fsSL -o "$api" \
  "https://repo1.maven.org/maven2/net/portswigger/burp/extensions/montoya-api/$version/montoya-api-$version.jar"
javac --release 21 -cp "$api" -d build/classes AgentsTrayRecorder.java
jar cf build/agents-tray-recorder.jar -C build/classes .
echo "built build/agents-tray-recorder.jar (Montoya API $version)"
