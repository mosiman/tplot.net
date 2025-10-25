namespace libtplot

type Resolution = 
    | Standard // (1 x 1) Full blocks: █
    | Quad // (2 x 2) Quad blocks: e.g. ▚ 
    | Sextant // (2 x 3) sextants: e.g. 🬗
    | Braille // (2 x 4) braille unicode: e.g. ⣝

[<RequireQualifiedAccess>]
module Resolution = 
    let getBitIndex (res: Resolution) (subX: int) (subY: int) : int =
        match res with
        | Standard -> 0
        | Quad -> 
            // 2x2 grid: top-left, top-right, bottom-left, bottom-right
            subY * 2 + subX
        | Sextant -> 
            // 2x3 grid, reading order
            subY * 2 + subX
        | Braille -> 
            // Braille positions: column major order
            // Left column (x=0): bits 0,1,2,6
            // Right column (x=1): bits 3,4,5,7
            if subX = 0 then
                if subY < 3 then subY else 6
            else
                if subY < 3 then subY + 3 else 7

    let resolutionDimensions (res: Resolution) : int * int =
        match res with
        | Standard -> (1, 1)
        | Quad -> (2, 2)
        | Sextant -> (2, 3)
        | Braille -> (2, 4)

    let getCharacter (res: Resolution) (mask: int) : char =
        match res with
        | Standard -> BlockChars.standard[0][0]
        | Quad -> BlockChars.quad[mask][0]
        | Sextant -> 
            if mask < BlockChars.sextant.Length then 
                BlockChars.sextant[mask][0]
            else ' '
        | Braille -> BlockChars.braille mask
