import org.jetbrains.intellij.platform.gradle.IntelliJPlatformType
import org.jetbrains.intellij.platform.gradle.TestFrameworkType
import org.jetbrains.kotlin.gradle.dsl.KotlinVersion

plugins {
    id("org.jetbrains.kotlin.jvm") version "2.3.21"
    id("org.jetbrains.intellij.platform") version "2.20.1"
}

group = providers.gradleProperty("pluginGroup").get()
version = providers.gradleProperty("pluginVersion").get()

repositories {
    mavenCentral()
    intellijPlatform {
        defaultRepositories()
    }
}

// The Kotlin stdlib, kotlinx.coroutines and kotlinx.serialization come from the IDE (gradle.properties:
// kotlin.stdlib.default.dependency=false); the plugin's jar carries none of them.
dependencies {
    intellijPlatform {
        create(providers.gradleProperty("platformType"), providers.gradleProperty("platformVersion"))
        bundledPlugins(providers.gradleProperty("platformBundledPlugins").map { list ->
            list.split(',').map(String::trim).filter(String::isNotEmpty)
        })
        testFramework(TestFrameworkType.Platform)
    }
    testImplementation("junit:junit:4.13.2")
    testImplementation("org.opentest4j:opentest4j:1.3.0")
}

kotlin {
    compilerOptions {
        // The oldest IDE the plugin loads in (2024.3) bundles Kotlin 2.0: no newer stdlib API, no newer language.
        // Kotlin 2.3 is the last compiler that takes 2.0 (2.5 wants 2.2 or later); its deprecation note is expected.
        apiVersion = KotlinVersion.KOTLIN_2_0
        languageVersion = KotlinVersion.KOTLIN_2_0
        freeCompilerArgs.add("-Xsuppress-version-warnings")
    }
}

intellijPlatform {
    // No GUI forms and no @NotNull instrumentation; no settings pages to index.
    instrumentCode = false
    buildSearchableOptions = false

    pluginConfiguration {
        id = providers.gradleProperty("pluginId")
        version = providers.gradleProperty("pluginVersion")
        ideaVersion {
            sinceBuild = providers.gradleProperty("pluginSinceBuild")
            untilBuild = provider { null }
        }
    }

    // verifyPlugin: the targeted platform (IntelliJ IDEA Community 2024.3), IntelliJ IDEA's release in
    // verifyIdeaVersion (empty: none), and installed IDEs given as -PverifyIdes=<folder>[,<folder>...].
    pluginVerification {
        ides {
            current()
            providers.gradleProperty("verifyIdeaVersion").orNull?.trim()?.takeIf(String::isNotEmpty)
                ?.let { create(IntelliJPlatformType.IntellijIdea, it) }
            providers.gradleProperty("verifyIdes").orNull
                ?.split(',')?.map(String::trim)?.filter(String::isNotEmpty)
                ?.forEach { local(it) }
        }
    }
}

tasks {
    // The plugin's own version for ide.attach, from gradle.properties.
    processResources {
        val pluginVersion = project.version.toString()
        inputs.property("pluginVersion", pluginVersion)
        filesMatching("**/plugin.properties") {
            expand("version" to pluginVersion)
        }
    }

    // Stable names without the version: build/distributions/agents-toolkit-launcher.zip holding
    // agents-toolkit-launcher/lib/agents-toolkit-launcher.jar (the version is in the jar's META-INF/plugin.xml).
    composedJar {
        archiveVersion = ""
    }
    buildPlugin {
        archiveVersion = ""
    }

    test {
        useJUnit()
    }
}
