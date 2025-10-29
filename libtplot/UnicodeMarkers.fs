namespace libtplot

// Maybe replace this with a struct down the line -- allows for fallback depending on terminal capabilities?
[<RequireQualifiedAccess>]
module UnicodeMarkers =
    let FBlock = '█'
    let HBlockTop = '▀'
    let HBlockBot = '▄'
    let HBlockLeft = '▌'
    let HBlockRight = '▐'

    let ShadedFBlockLight = '░'

    let BoxVUpper = '╵'
    let BoxVLower = '╷'

    let BoxVHeavy = '┃'
    let BoxVHeavyTripleDash = '┇'
    let BoxVDouble = '║'
    
    let QBlockBL = '▖'
    let QBlockBR = '▗'
    let QBlockTL = '▘'
    let QBlockTR = '▝'

    // └ ┘ ├ ┤ ┬ ┴ ┼
    let BoxH = '─'
    let BoxV = '│'
    let BoxCornerTL = '┌'
    let BoxCornerTR = '┐'
    let BoxCornerBL = '└'
    let BoxCornerBR = '┘'

    let BoxVHR = '├'
    let BoxVHL = '┤'
    let BoxHVB = '┬'
    let BoxHVT = '┴'
    let BoxHV = '┼'

[<RequireQualifiedAccess>]
module BlockChars =
    // Standard: just full block
    let standard = [| "█" |]
    
    // Quad blocks (2x2): indexed by binary pattern
    let quad = [|
        " "; "▘"; "▝"; "▀";  // 0000: none, 0001: TL, 0010: TR, 0011: TL+TR (top)
        "▖"; "▌"; "▞"; "▛";  // 0100: BL, 0101: TL+BL (left), 0110: TR+BL (diag), 0111: TL+TR+BL
        "▗"; "▚"; "▐"; "▜";  // 1000: BR, 1001: TL+BR (diag), 1010: TR+BR (right), 1011: TL+TR+BR
        "▄"; "▙"; "▟"; "█"   // 1100: BL+BR (bottom), 1101: TL+BL+BR, 1110: TR+BL+BR, 1111: all
    |]
    
    // Sextant blocks (2x3): indexed by binary pattern
    // Bit order (left-to-right, top-to-bottom):
    // 0 1
    // 2 3
    // 4 5
    let sextant = [|
        " "; "🬀"; "🬁"; "🬂"; "🬃"; "🬄"; "🬅"; "🬆"; 
        "🬇"; "🬈"; "🬉"; "🬊"; "🬋"; "🬌"; "🬍"; "🬎";
        "🬏"; "🬐"; "🬑"; "🬒"; "🬓"; "🬔"; "🬕"; "🬖";
        "🬗"; "🬘"; "🬙"; "🬚"; "🬛"; "🬜"; "🬝"; "🬞";
        "🬟"; "🬠"; "🬡"; "🬢"; "🬣"; "🬤"; "🬥"; "🬦";
        "🬧"; "🬨"; "🬩"; "🬪"; "🬫"; "🬬"; "🬭"; "🬮";
        "🬯"; "🬰"; "🬱"; "🬲"; "🬳"; "🬴"; "🬵"; "🬶";
        "🬷"; "🬸"; "🬹"; "🬺"; "🬻"; "🬼"; "🬽"; "🬾"; "🬿"
    |]
    
    // Braille (2x4): Braille Unicode pattern
    // Standard braille bit positions (ISO 11548-1):
    // 0 3
    // 1 4
    // 2 5
    // 6 7
    let braille (bits: int) =
        char (0x2800 + bits)
