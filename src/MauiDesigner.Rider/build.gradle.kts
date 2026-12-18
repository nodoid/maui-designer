plugins {
    id("java")
    id("org.jetbrains.intellij.platform") version "2.20.1"
}

group = "com.paulfjohnson"
version = "1.0.0"

repositories {
    mavenCentral()
    intellijPlatform {
        defaultRepositories()
    }
}

dependencies {
    intellijPlatform {
        local(providers.gradleProperty("riderPath").orElse("/Applications/Rider.app"))
        bundledPlugin("com.intellij.modules.jcef")
    }
}

java {
    sourceCompatibility = JavaVersion.VERSION_21
    targetCompatibility = JavaVersion.VERSION_21
}

intellijPlatform {
    instrumentCode = false
    pluginConfiguration {
        id = "com.paulfjohnson.mauidesigner"
        name = "MAUI Designer"
        version = project.version.toString()
        vendor {
            name = "Paul F. Johnson"
            url = "https://github.com/nodoid"
        }
        description = """
            <p>A visual designer for .NET MAUI XAML pages, based on the WinUI designer architecture.</p>
            <p>Open any .xaml page in a MAUI project and use <b>Tools | Open MAUI Designer</b>.
            The designer shows a live layout, a MAUI-only toolbox, a property grid, an outline, and the XAML source.</p>
            <p>Requires the .NET 11 runtime. The surface server is bundled in the plugin.</p>
        """.trimIndent()
        ideaVersion {
            sinceBuild = "263"
            untilBuild = "263.*"
        }
    }
}

tasks {
    prepareSandbox {
        from(layout.projectDirectory.dir("surface")) {
            into("MauiDesigner.Rider/surface")
        }
    }
}
