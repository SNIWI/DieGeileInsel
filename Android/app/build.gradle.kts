plugins {
    id("com.android.application")
    id("org.jetbrains.kotlin.android")
}

// Versionsnummer wie bei Windows und Linux; der Code wächst mit jedem Build in CI
val inselVersion = "2.0.0"
val buildNummer = (System.getenv("GITHUB_RUN_NUMBER") ?: "1").toInt()

android {
    namespace = "de.sniwi.insel"
    compileSdk = 34

    defaultConfig {
        applicationId = "de.sniwi.insel"
        minSdk = 26          // Android 8: Überlagerungen und Mitteilungskanäle
        targetSdk = 34
        versionCode = buildNummer
        versionName = inselVersion
    }

    // Eigener Schlüssel aus GitHub-Secrets, sonst der Debug-Schlüssel (reicht zum Installieren)
    val ks = System.getenv("ANDROID_KEYSTORE_FILE")
    signingConfigs {
        if (ks != null) {
            create("insel") {
                storeFile = file(ks)
                storePassword = System.getenv("ANDROID_KEYSTORE_PASSWORD")
                keyAlias = System.getenv("ANDROID_KEY_ALIAS")
                keyPassword = System.getenv("ANDROID_KEY_PASSWORD")
            }
        }
    }

    buildTypes {
        release {
            isMinifyEnabled = true
            isShrinkResources = true
            proguardFiles(getDefaultProguardFile("proguard-android-optimize.txt"), "proguard-rules.pro")
            signingConfig = if (ks != null) signingConfigs.getByName("insel") else signingConfigs.getByName("debug")
        }
    }

    compileOptions {
        sourceCompatibility = JavaVersion.VERSION_17
        targetCompatibility = JavaVersion.VERSION_17
    }
    kotlinOptions { jvmTarget = "17" }
    buildFeatures { buildConfig = true }
}
