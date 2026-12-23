import AppKit
import CoreGraphics
import CoreText
import Foundation

let W: CGFloat = 1920
let H: CGFloat = 1080

func color(_ r: CGFloat, _ g: CGFloat, _ b: CGFloat, _ a: CGFloat = 1.0) -> NSColor {
    return NSColor(calibratedRed: r / 255.0, green: g / 255.0, blue: b / 255.0, alpha: a)
}

let gold = color(236, 198, 92)
let goldBright = color(255, 226, 148)
let parchment = color(238, 232, 216)
let muted = color(186, 178, 158)
let ink = color(6, 8, 11)

let args = CommandLine.arguments
let outDir = args.count > 1 ? args[1] : "."
let assetsDir = args.count > 2 ? args[2] : "."

func loadCG(_ path: String) -> CGImage? {
    guard let ns = NSImage(contentsOfFile: path) else { return nil }
    var rect = NSRect(origin: .zero, size: ns.size)
    return ns.cgImage(forProposedRect: &rect, context: nil, hints: nil)
}

func render(_ name: String, _ draw: (CGContext, CGFloat, CGFloat) -> Void) {
    let space = CGColorSpaceCreateDeviceRGB()
    guard let cg = CGContext(data: nil, width: Int(W), height: Int(H), bitsPerComponent: 8,
                             bytesPerRow: Int(W) * 4, space: space,
                             bitmapInfo: CGImageAlphaInfo.premultipliedLast.rawValue) else {
        fatalError("Could not create context")
    }
    cg.setAllowsAntialiasing(true)
    cg.setShouldAntialias(true)
    cg.interpolationQuality = .high
    draw(cg, CGFloat(W), CGFloat(H))
    guard let image = cg.makeImage() else { fatalError("Could not make image") }
    let rep = NSBitmapImageRep(cgImage: image)
    guard let data = rep.representation(using: .png, properties: [:]) else { fatalError("PNG encode failed") }
    let url = URL(fileURLWithPath: outDir).appendingPathComponent(name)
    do { try data.write(to: url) } catch { fatalError("Write failed \(url): \(error)") }
}

func drawText(_ cg: CGContext, _ text: String, fontName: String, size: CGFloat, color: NSColor,
              x: CGFloat, top: CGFloat, align: String = "left", tracking: CGFloat = 0,
              shadow: Bool = true, shadowAlpha: CGFloat = 0.75) {
    let font = CTFontCreateWithName(fontName as CFString, size, nil)
    let attrs: [NSAttributedString.Key: Any] = [
        NSAttributedString.Key(kCTFontAttributeName as String): font,
        NSAttributedString.Key(kCTForegroundColorAttributeName as String): color.cgColor,
        NSAttributedString.Key(kCTKernAttributeName as String): NSNumber(value: Double(tracking))
    ]
    let attr = NSAttributedString(string: text, attributes: attrs)
    let line = CTLineCreateWithAttributedString(attr)
    var ascent: CGFloat = 0, descent: CGFloat = 0, leading: CGFloat = 0
    let width = CGFloat(CTLineGetTypographicBounds(line, &ascent, &descent, &leading))
    var px = x
    if align == "center" { px = x - width * 0.5 }
    else if align == "right" { px = x - width }
    let baseline = H - top - ascent
    if shadow {
        cg.saveGState()
        cg.textPosition = CGPoint(x: px + 2.5, y: baseline - 3.5)
        let shadowAttrs: [NSAttributedString.Key: Any] = [
            NSAttributedString.Key(kCTFontAttributeName as String): font,
            NSAttributedString.Key(kCTForegroundColorAttributeName as String): NSColor(calibratedWhite: 0, alpha: shadowAlpha).cgColor,
            NSAttributedString.Key(kCTKernAttributeName as String): NSNumber(value: Double(tracking))
        ]
        let sline = CTLineCreateWithAttributedString(NSAttributedString(string: text, attributes: shadowAttrs))
        CTLineDraw(sline, cg)
        cg.restoreGState()
    }
    cg.textPosition = CGPoint(x: px, y: baseline)
    CTLineDraw(line, cg)
}

func textWidth(_ text: String, fontName: String, size: CGFloat, tracking: CGFloat = 0) -> CGFloat {
    let font = CTFontCreateWithName(fontName as CFString, size, nil)
    let attrs: [NSAttributedString.Key: Any] = [
        NSAttributedString.Key(kCTFontAttributeName as String): font,
        NSAttributedString.Key(kCTKernAttributeName as String): NSNumber(value: Double(tracking))
    ]
    let line = CTLineCreateWithAttributedString(NSAttributedString(string: text, attributes: attrs))
    return CGFloat(CTLineGetTypographicBounds(line, nil, nil, nil))
}

func fillRectTop(_ cg: CGContext, x: CGFloat, top: CGFloat, w: CGFloat, h: CGFloat, c: NSColor) {
    cg.setFillColor(c.cgColor)
    cg.fill(CGRect(x: x, y: H - top - h, width: w, height: h))
}

func roundedTop(_ cg: CGContext, x: CGFloat, top: CGFloat, w: CGFloat, h: CGFloat, r: CGFloat, fill: NSColor, stroke: NSColor? = nil, lineWidth: CGFloat = 1.0) {
    let rect = CGRect(x: x, y: H - top - h, width: w, height: h)
    let path = CGPath(roundedRect: rect, cornerWidth: r, cornerHeight: r, transform: nil)
    cg.addPath(path)
    cg.setFillColor(fill.cgColor)
    cg.fillPath()
    if let stroke = stroke {
        cg.addPath(path)
        cg.setStrokeColor(stroke.cgColor)
        cg.setLineWidth(lineWidth)
        cg.strokePath()
    }
}

func gradientBackground(_ cg: CGContext, topColor: NSColor, bottomColor: NSColor) {
    let space = CGColorSpaceCreateDeviceRGB()
    let colors = [topColor.cgColor, bottomColor.cgColor] as CFArray
    if let g = CGGradient(colorsSpace: space, colors: colors, locations: [0, 1]) {
        cg.drawLinearGradient(g, start: CGPoint(x: 0, y: H), end: CGPoint(x: 0, y: 0), options: [])
    }
}

func drawVignette(_ cg: CGContext, alpha: CGFloat = 0.78) {
    let space = CGColorSpaceCreateDeviceRGB()
    let colors = [NSColor(calibratedWhite: 0, alpha: 0).cgColor,
                  NSColor(calibratedWhite: 0, alpha: alpha).cgColor] as CFArray
    if let g = CGGradient(colorsSpace: space, colors: colors, locations: [0, 1]) {
        cg.drawRadialGradient(g, startCenter: CGPoint(x: W * 0.5, y: H * 0.56),
                              startRadius: 80, endCenter: CGPoint(x: W * 0.5, y: H * 0.5),
                              endRadius: 1300, options: [.drawsAfterEndLocation])
    }
}

func drawBackgroundImage(_ cg: CGContext, path: String, darken: CGFloat) {
    gradientBackground(cg, topColor: color(11, 14, 18), bottomColor: color(4, 6, 9))
    if let img = loadCG(path) {
        let iw = CGFloat(img.width), ih = CGFloat(img.height)
        let scale = max(W / iw, H / ih)
        let dw = iw * scale, dh = ih * scale
        cg.draw(img, in: CGRect(x: (W - dw) * 0.5, y: (H - dh) * 0.5, width: dw, height: dh))
    }
    if darken > 0 {
        fillRectTop(cg, x: 0, top: 0, w: W, h: H, c: NSColor(calibratedWhite: 0.015, alpha: darken))
    }
    drawVignette(cg, alpha: 0.62)
}

func drawEmblem(_ cg: CGContext, path: String, cx: CGFloat, top: CGFloat, size: CGFloat) {
    if let img = loadCG(path) {
        let rect = CGRect(x: cx - size * 0.5, y: H - top - size, width: size, height: size)
        cg.saveGState()
        cg.addEllipse(in: rect.insetBy(dx: size * 0.015, dy: size * 0.015))
        cg.clip()
        cg.draw(img, in: rect)
        cg.restoreGState()
    }
}

func drawTitleCard(_ lang: String) {
    let isEs = lang == "es"
    let title = isEs ? "FORJA TU LEYENDA" : "FORGE YOUR LEGEND"
    let overline = isEs ? "ESTRATEGIA EN TIEMPO REAL EN LA ERA DE LOS IMPERIOS" : "REAL-TIME STRATEGY IN THE AGE OF EMPIRES"
    render("title_\(lang).png") { cg, w, h in
        drawBackgroundImage(cg, path: assetsDir + "/ui_bg_main.bmp", darken: 0.62)
        drawEmblem(cg, path: assetsDir + "/ui_emblem.bmp", cx: w * 0.5, top: 120, size: 190)
        fillRectTop(cg, x: 700, top: 372, w: 520, h: 2, c: gold)
        drawText(cg, "ANCIENT WARS", fontName: "AvenirNextCondensed-DemiBold", size: 62, color: parchment,
                 x: w * 0.5, top: 390, align: "center", tracking: 12)
        drawText(cg, "SPARTA", fontName: "Georgia-Bold", size: 196, color: goldBright,
                 x: w * 0.5, top: 450, align: "center", tracking: 18)
        drawText(cg, title, fontName: "AvenirNextCondensed-DemiBold", size: 46, color: parchment,
                 x: w * 0.5, top: 704, align: "center", tracking: 8)
        fillRectTop(cg, x: 760, top: 786, w: 400, h: 1.5, c: color(236, 198, 92, 0.65))
        drawText(cg, overline, fontName: "AvenirNextCondensed-Medium", size: 25, color: muted,
                 x: w * 0.5, top: 812, align: "center", tracking: 3.5)
    }
}

func drawFeature(lang: String, key: String, overline: String, headline: String, subline: String) {
    render("feat_\(lang)_\(key).png") { cg, w, h in
        let panelX: CGFloat = 92
        let panelH: CGFloat = 166
        let panelTop = h - 126 - panelH
        let headlineSize: CGFloat = 54
        let subSize: CGFloat = 27
        let overSize: CGFloat = 21
        let hw = textWidth(headline, fontName: "Georgia-Bold", size: headlineSize, tracking: 2)
        let sw = textWidth(subline, fontName: "AvenirNextCondensed-Medium", size: subSize, tracking: 1.2)
        let ow = textWidth(overline, fontName: "AvenirNextCondensed-DemiBold", size: overSize, tracking: 4.5)
        let panelW = min(1690, max(hw, sw, ow) + 94)
        // soft dark plate with gold accent
        let space = CGColorSpaceCreateDeviceRGB()
        let colors = [NSColor(calibratedRed: 0.02, green: 0.025, blue: 0.03, alpha: 0.88).cgColor,
                      NSColor(calibratedRed: 0.02, green: 0.025, blue: 0.03, alpha: 0.62).cgColor] as CFArray
        if let g = CGGradient(colorsSpace: space, colors: colors, locations: [0, 1]) {
            cg.saveGState()
            let rect = CGRect(x: panelX, y: h - panelTop - panelH, width: panelW, height: panelH)
            let path = CGPath(roundedRect: rect, cornerWidth: 8, cornerHeight: 8, transform: nil)
            cg.addPath(path)
            cg.clip()
            cg.drawLinearGradient(g, start: CGPoint(x: panelX, y: 0), end: CGPoint(x: panelX + panelW, y: 0), options: [])
            cg.restoreGState()
        }
        fillRectTop(cg, x: panelX, top: panelTop, w: 6, h: panelH, c: gold)
        fillRectTop(cg, x: panelX + 6, top: panelTop, w: panelW - 6, h: 1, c: color(236, 198, 92, 0.55))
        fillRectTop(cg, x: panelX + 6, top: panelTop + panelH - 1, w: panelW - 6, h: 1, c: color(236, 198, 92, 0.28))
        drawText(cg, overline, fontName: "AvenirNextCondensed-DemiBold", size: overSize, color: gold,
                 x: panelX + 40, top: panelTop + 20, tracking: 4.5, shadowAlpha: 0.5)
        drawText(cg, headline, fontName: "Georgia-Bold", size: headlineSize, color: parchment,
                 x: panelX + 38, top: panelTop + 50, tracking: 2)
        drawText(cg, subline, fontName: "AvenirNextCondensed-Medium", size: subSize, color: muted,
                 x: panelX + 40, top: panelTop + 120, tracking: 1.2, shadowAlpha: 0.5)
    }
}

func drawEndCard(_ lang: String) {
    let isEs = lang == "es"
    let tagline = isEs ? "FORJA TU LEYENDA" : "FORGE YOUR LEGEND"
    let features: [String] = isEs ? [
        "3 FACCIONES  ·  12 CAMPAÑAS  ·  67 UNIDADES  ·  70 EDIFICIOS",
        "GUERRA TERRESTRE Y NAVAL  ·  MURALLAS Y PUERTAS COMPLETAS",
        "ECONOMÍA  ·  DIPLOMACIA  ·  FORMACIONES  ·  DISEÑO DE UNIDADES",
        "INGLÉS  ·  ESPAÑOL  ·  FRANCÉS",
        "HASTA 4 JUGADORES ONLINE"
    ] : [
        "3 FACTIONS  ·  12 CAMPAIGNS  ·  67 UNITS  ·  70 BUILDINGS",
        "EPIC LAND & NAVAL WARFARE  ·  COMPLETE WALLS & GATES",
        "ECONOMY  ·  DIPLOMACY  ·  FORMATIONS  ·  UNIT DESIGNER",
        "ENGLISH  ·  ESPAÑOL  ·  FRANÇAIS",
        "UP TO 4 PLAYERS ONLINE"
    ]
    let outNow = isEs ? "YA DISPONIBLE  ·  PC  ·  MAC  ·  LINUX  ·  WEB" : "OUT NOW  ·  PC  ·  MAC  ·  LINUX  ·  WEB"
    render("end_\(lang).png") { cg, w, h in
        drawBackgroundImage(cg, path: assetsDir + "/ui_bg_main.bmp", darken: 0.76)
        drawEmblem(cg, path: assetsDir + "/ui_emblem.bmp", cx: w * 0.5, top: 92, size: 152)
        fillRectTop(cg, x: 700, top: 264, w: 520, h: 2, c: gold)
        drawText(cg, "ANCIENT WARS", fontName: "AvenirNextCondensed-DemiBold", size: 48, color: parchment,
                 x: w * 0.5, top: 282, align: "center", tracking: 11)
        drawText(cg, "SPARTA", fontName: "Georgia-Bold", size: 132, color: goldBright,
                 x: w * 0.5, top: 332, align: "center", tracking: 16)
        drawText(cg, tagline, fontName: "AvenirNextCondensed-DemiBold", size: 34, color: parchment,
                 x: w * 0.5, top: 482, align: "center", tracking: 8)
        fillRectTop(cg, x: 330, top: 552, w: 1260, h: 1.5, c: color(236, 198, 92, 0.5))
        var y: CGFloat = 592
        for (i, line) in features.enumerated() {
            let c = i == 3 ? goldBright : (i == 4 ? goldBright : parchment)
            drawText(cg, line, fontName: "AvenirNextCondensed-Medium", size: 29, color: c,
                     x: w * 0.5, top: y, align: "center", tracking: 2.2)
            y += 50
        }
        fillRectTop(cg, x: 360, top: 900, w: 1200, h: 1.5, c: color(236, 198, 92, 0.5))
        roundedTop(cg, x: 610, top: 936, w: 700, h: 64, r: 6, fill: color(20, 18, 14, 0.86), stroke: gold, lineWidth: 2)
        drawText(cg, outNow, fontName: "AvenirNextCondensed-DemiBold", size: 28, color: goldBright,
                 x: w * 0.5, top: 955, align: "center", tracking: 3.5)
    }
}

func drawLowerGradient(_ name: String, top: Bool) {
    render(name) { cg, w, h in
        let space = CGColorSpaceCreateDeviceRGB()
        let a: CGFloat = top ? 0.58 : 0.70
        let colors = top
            ? [NSColor(calibratedWhite: 0, alpha: a).cgColor, NSColor(calibratedWhite: 0, alpha: 0).cgColor] as CFArray
            : [NSColor(calibratedWhite: 0, alpha: 0).cgColor, NSColor(calibratedWhite: 0, alpha: a).cgColor] as CFArray
        if let g = CGGradient(colorsSpace: space, colors: colors, locations: [0, 1]) {
            let height: CGFloat = top ? 250 : 340
            let rect = top ? CGRect(x: 0, y: h - height, width: w, height: height) : CGRect(x: 0, y: 0, width: w, height: height)
            cg.saveGState(); cg.clip(to: rect)
            cg.drawLinearGradient(g, start: CGPoint(x: 0, y: top ? h : 0), end: CGPoint(x: 0, y: top ? h - height : height), options: [])
            cg.restoreGState()
        }
    }
}

func drawWatermark(_ lang: String) {
    render("watermark_\(lang).png") { cg, w, h in
        let text = "ANCIENT WARS: SPARTA"
        drawText(cg, text, fontName: "AvenirNextCondensed-DemiBold", size: 22, color: color(238, 232, 216, 0.72),
                 x: w - 58, top: 44, align: "right", tracking: 4, shadow: false)
    }
}

let featureDefs: [(String, String, String, String, String, String, String)] = [
    ("factions", "THREE GREAT CIVILIZATIONS", "SPARTA · PERSIA · EGYPT", "Choose your empire. Rewrite history.",
     "TRES GRANDES CIVILIZACIONES", "ESPARTANOS · PERSAS · EGIPCIOS", "Elige tu imperio. Reescribe la historia."),
    ("campaigns", "CAMPAIGN", "12 STORY CAMPAIGNS", "4 missions for every faction — 12 unique battlefields.",
     "CAMPAÑA", "12 CAMPAÑAS DE HISTORIA", "4 misiones por facción — 12 campos de batalla únicos."),
    ("cities", "EMPIRES ARE BUILT", "GREAT CITIES. COMPLETE WALLS.", "70 buildings · gates · watchtowers · full fortifications.",
     "SE CONSTRUYEN IMPERIOS", "GRANDES CIUDADES. MURALLAS COMPLETAS.", "70 edificios · puertas · torres · fortificaciones completas."),
    ("units", "EVERY SOLDIER. EVERY MACHINE.", "67 UNITS. ONE BATTLEFIELD.", "Infantry · cavalry · elephants · siege engines · fleets.",
     "CADA SOLDADO. CADA MÁQUINA.", "67 UNIDADES. UN CAMPO DE BATALLA.", "Infantería · caballería · elefantes · asedio · flotas."),
    ("land", "TOTAL WAR", "EPIC LAND BATTLES", "Formations, heroes, abilities and massive sieges.",
     "GUERRA TOTAL", "BATALLAS TERRESTRES ÉPICAS", "Formaciones, héroes, habilidades y grandes asedios."),
    ("naval", "COMMAND THE AEGEAN", "NAVAL WARFARE", "Warships, rams and combined land-sea assaults.",
     "DOMINA EL EGEO", "GUERRA NAVAL", "Buques de guerra, espolones y ataques combinados."),
    ("languages", "PLAY IN YOUR LANGUAGE", "ENGLISH · ESPAÑOL · FRANÇAIS", "Fully localized interface, missions and voice-over.",
     "JUEGA EN TU IDIOMA", "INGLÉS · ESPAÑOL · FRANCÉS", "Interfaz, misiones y voces completamente localizadas."),
    ("multiplayer", "FRIENDS & RIVALS", "UP TO 4 PLAYERS ONLINE", "Head-to-head and allied multiplayer battles.",
     "AMIGOS Y RIVALES", "HASTA 4 JUGADORES ONLINE", "Batallas multijugador en duelo o en alianza."),
    ("mechanics", "RICH RTS GAMEPLAY", "ECONOMY · DIPLOMACY · FORMATIONS", "Unit designer, techs, trade, walls, gates and hero abilities.",
     "RICA JUGABILIDAD RTS", "ECONOMÍA · DIPLOMACIA · FORMACIONES", "Diseñador de unidades, tecnologías, comercio, murallas, puertas y habilidades.")
]

for lang in ["en", "es"] {
    drawTitleCard(lang)
    drawEndCard(lang)
    drawWatermark(lang)
    for d in featureDefs {
        if lang == "en" {
            drawFeature(lang: lang, key: d.0, overline: d.1, headline: d.2, subline: d.3)
        } else {
            drawFeature(lang: lang, key: d.0, overline: d.4, headline: d.5, subline: d.6)
        }
    }
}
render("letterbox_top.png") { cg, w, h in
    fillRectTop(cg, x: 0, top: 0, w: w, h: 74, c: color(3, 5, 8, 0.80))
}
render("letterbox_bottom.png") { cg, w, h in
    fillRectTop(cg, x: 0, top: h - 74, w: w, h: 74, c: color(3, 5, 8, 0.80))
}
print("Trailer overlays rendered in \(outDir)")
