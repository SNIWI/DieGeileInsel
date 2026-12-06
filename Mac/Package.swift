// swift-tools-version:5.9
// Die Geile Insel für macOS. Bauen: ./Insel-bauen.command (oder Package.swift in Xcode öffnen).
import PackageDescription

let package = Package(
    name: "DieGeileInsel",
    platforms: [.macOS(.v13)],
    targets: [
        .executableTarget(
            name: "DieGeileInsel",
            path: "Sources/DieGeileInsel",
            linkerSettings: [
                .linkedFramework("AppKit"),
                .linkedFramework("SwiftUI"),
                .linkedFramework("IOKit"),
                .linkedFramework("IOBluetooth"),
                .linkedFramework("EventKit"),
                .linkedFramework("ServiceManagement"),
            ]
        )
    ]
)
