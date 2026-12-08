// The app icon's master PNG: the SVG drawn by AppKit (NSImage reads SVG) into a transparent square, on the macOS icon
// grid: the artwork in the middle 824 of every 1024 pixels, as Apple's template places an app icon's body. Quick Look's
// thumbnail drew the SVG at its own 64 px in a corner of the canvas.
//
//   swift frontend/macos/scripts/render-icon.swift <icon.svg> <out.png> <pixels>
import AppKit

let arguments = CommandLine.arguments
guard arguments.count == 4, let pixels = Int(arguments[3]), pixels > 0 else {
    FileHandle.standardError.write(Data("usage: render-icon.swift <icon.svg> <out.png> <pixels>\n".utf8))
    exit(2)
}
guard let image = NSImage(contentsOf: URL(fileURLWithPath: arguments[1])) else {
    FileHandle.standardError.write(Data("AppKit could not read \(arguments[1])\n".utf8))
    exit(1)
}
guard let bitmap = NSBitmapImageRep(bitmapDataPlanes: nil, pixelsWide: pixels, pixelsHigh: pixels,
                                    bitsPerSample: 8, samplesPerPixel: 4, hasAlpha: true, isPlanar: false,
                                    colorSpaceName: .deviceRGB, bytesPerRow: 0, bitsPerPixel: 0)
else { exit(1) }

let body = Double(pixels) * 824 / 1024
let margin = (Double(pixels) - body) / 2
bitmap.size = NSSize(width: pixels, height: pixels)
NSGraphicsContext.saveGraphicsState()
NSGraphicsContext.current = NSGraphicsContext(bitmapImageRep: bitmap)
NSGraphicsContext.current?.imageInterpolation = .high
image.draw(in: NSRect(x: margin, y: margin, width: body, height: body), from: .zero, operation: .sourceOver,
           fraction: 1)
NSGraphicsContext.restoreGraphicsState()

guard let png = bitmap.representation(using: .png, properties: [:]) else { exit(1) }
do {
    try png.write(to: URL(fileURLWithPath: arguments[2]))
} catch {
    FileHandle.standardError.write(Data("Could not write \(arguments[2]): \(error.localizedDescription)\n".utf8))
    exit(1)
}
