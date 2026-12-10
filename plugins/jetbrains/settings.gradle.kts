plugins {
    // Lets Gradle download the JDK 21 the plugin compiles with when this machine has none (Gradle toolchains).
    id("org.gradle.toolchains.foojay-resolver-convention") version "1.0.0"
}

// The plugin's folder in the sandbox, in the ZIP and in an IDE's plugins folder.
rootProject.name = providers.gradleProperty("pluginName").get()
