import AppKit
import ImageIO

// Same monotonic clock and whole-canvas contract as the Windows v1 manifest.
final class FramePlayer {
    struct Clip {
        let pictures: [NSImage]
        let ends: [Int]
        let loop: Bool
        func at(_ ms: Int) -> NSImage? {
            guard let total = ends.last, loop || ms < total else { return nil }
            let offset = max(ms, 0) % total
            guard let i = ends.firstIndex(where: { $0 > offset }) else { return nil }
            return pictures[i]
        }
    }
    private struct Entry: Decodable {
        struct Row: Decodable { let file: String; let ms: Int }
        let frames: [Row]
        let loop: Bool
    }
    private var clips = [String: Clip]()
    private var poses = [String: Int]()
    private var key = ""
    private var start = 0
    private var serial = -1
    private static let actions = Set("idle work low stopped done happy night medal thinking entry sleep drag land tap_head tap_horn tap_curl tap_hold tap_ear tap_left_cheek tap_right_cheek tap_hand tap_rapid tap_wake tap_laptop".split(separator: " ").map(String.init))
    private static let cells = ["idle":0,"work":1,"low":2,"done":3,"happy":4,"sleep":5,"medal":7]
    var animated: Bool { !clips.isEmpty }

    private static func bytes(_ url: URL, maxSize: Int) -> Data? {
        guard let attrs = try? url.resourceValues(forKeys: [.isRegularFileKey, .fileSizeKey]),
              attrs.isRegularFile == true, let size = attrs.fileSize, size <= maxSize,
              url.resolvingSymlinksInPath().path == url.standardizedFileURL.path else { return nil }
        return try? Data(contentsOf: url)
    }
    init(root: URL?) {
        guard let root, let data = Self.bytes(root.appendingPathComponent("manifest.json"), maxSize: 262144),
              let doc = try? JSONSerialization.jsonObject(with: data) as? Object,
              let version = doc["version"] as? NSNumber, CFGetTypeID(version) != CFBooleanGetTypeID(), version == 1,
              let entries = doc["clips"] as? Object, entries.count <= 64 else { return }
        var budget = 192 * 1024 * 1024
        for (action, value) in entries where Self.actions.contains(action) {
            guard let fields = value as? Object, let name = fields["fallback"] as? String, let cell = Self.cells[name] else { continue }
            poses[action] = cell
            guard let json = try? JSONSerialization.data(withJSONObject: fields),
                  let entry = try? JSONDecoder().decode(Entry.self, from: json),
                  (1...600).contains(entry.frames.count) else { continue }
            var images = [NSImage](), ends = [Int]()
            var cost = 0
            for row in entry.frames {
                guard (1...60000).contains(row.ms), row.file.utf8.count <= 128,
                      row.file.range(of: #"\A(?:[a-zA-Z0-9_-]+/)*[a-zA-Z0-9_-]+\.png\z"#, options: .regularExpression) != nil,
                      let png = Self.bytes(root.appendingPathComponent(row.file), maxSize: 8388608),
                      let image = Self.decode(png, remaining: budget - cost),
                      images.first == nil || images.first?.size == image.size else { break }
                cost += Int(image.size.width * image.size.height) * 4
                images.append(image)
                ends.append((ends.last ?? 0) + row.ms)
            }
            if images.count == entry.frames.count {
                budget -= cost
                clips[action] = Clip(pictures: images, ends: ends, loop: entry.loop)
            }
        }
    }
    private static let crcTable: [UInt32] = (0..<256).map { index in
        var word = UInt32(index)
        for _ in 0..<8 {
            word = (word >> 1) ^ ((word & 1) == 1 ? 0xedb88320 : 0)
        }
        return word
    }
    private static func decode(_ png: Data, remaining: Int) -> NSImage? {
        guard png.count >= 57, png.prefix(8).elementsEqual([137,80,78,71,13,10,26,10]),
              png[24] == 8, png[25] == 6 else { return nil }
        var i = 8
        while i <= png.count - 12 {
            let length = png[i..<(i+4)].reduce(0) { $0 * 256 + Int($1) }
            guard length <= png.count - i - 12, !png[(i+4)..<(i+8)].elementsEqual("acTL".utf8) else { return nil }
            let end = i + length + 8
            var crc = UInt32.max
            for byte in png[(i+4)..<end] {
                crc = (crc >> 8) ^ crcTable[Int((crc ^ UInt32(byte)) & 255)]
            }
            let expected = png[end..<(end+4)].reduce(UInt32(0)) { ($0 << 8) | UInt32($1) }
            guard ~crc == expected else { return nil }
            i += length + 12
        }
        guard i == png.count, png.suffix(8).elementsEqual([73,69,78,68,174,66,96,130]),
              let src = CGImageSourceCreateWithData(png as CFData, nil), CGImageSourceGetCount(src) == 1,
              let props = CGImageSourceCopyPropertiesAtIndex(src, 0, nil) as? [CFString:Any],
              let w = props[kCGImagePropertyPixelWidth] as? Int, let h = props[kCGImagePropertyPixelHeight] as? Int,
              (1...2048).contains(w), (1...2048).contains(h), 4*w*h <= remaining,
              let cg = CGImageSourceCreateImageAtIndex(src, 0, nil), CGImageSourceGetStatusAtIndex(src, 0).rawValue == 0,
              let context = CGContext(data: nil, width: w, height: h, bitsPerComponent: 8, bytesPerRow: 4*w,
                                      space: CGColorSpaceCreateDeviceRGB(), bitmapInfo: CGImageAlphaInfo.premultipliedLast.rawValue | CGBitmapInfo.byteOrder32Big.rawValue),
              let pixels = context.data?.assumingMemoryBound(to: UInt8.self) else { return nil }
        context.draw(cg, in: CGRect(x: 0, y: 0, width: w, height: h))
        let alpha = stride(from: 3, to: 4*w*h, by: 4)
        guard alpha.contains(where: { pixels[$0] == 0 }), alpha.contains(where: { pixels[$0] > 0 }),
              let complete = context.makeImage() else { return nil }
        return NSImage(cgImage: complete, size: NSSize(width: w, height: h))
    }
    func sample(_ action: String, trigger: Int, ms: Int, fallback: Int) -> (NSImage?, Int) {
        if key != action || serial != trigger || ms < start {
            key = action
            serial = trigger
            start = ms
        }
        return (clips[action]?.at(ms - start), poses[action] ?? fallback)
    }
}
