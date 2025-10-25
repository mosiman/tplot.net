namespace libtplot

open System;

type Canvas = char[,]

[<RequireQualifiedAccess>]
module Canvas =
    let New (height: int) (width: int): Canvas =
        Array2D.create height width ' '

    // Not the most functional -- rethink this later?
    let SetCell (p: Pixel) (c: char) (cvs: Canvas) =
        cvs[p.Row,p.Col] <- c

    let Blit (source: Canvas) (destPixel: Pixel) (dest: Canvas) =
        // Copy source onto dest at position destRow, destCol
        let sourceHeight = Array2D.length1 source
        let sourceWidth = Array2D.length2 source
        let destHeight = Array2D.length1 dest
        let destWidth = Array2D.length2 dest
        
        // Calculate how much space is available in dest
        let availableHeight = destHeight - destPixel.Row
        let availableWidth = destWidth - destPixel.Col
        
        // Take the minimum of source size and available space
        let blittedHeight = min sourceHeight availableHeight
        let blittedWidth = min sourceWidth availableWidth
        
        Array2D.blit source 0 0 dest destPixel.Row destPixel.Col blittedHeight blittedWidth

    let Render (cvs: Canvas) =
        Console.WriteLine " 01234567890123456789"
        for row in 0 .. Array2D.length1 cvs - 1 do
            Console.Write $"{row % 10}"
            for col in 0 .. Array2D.length2 cvs - 1 do
                Console.Write $"{cvs[row,col]}"
            Console.Write "\n"
        Console.WriteLine " 01234567890123456789"
        ()

    let SetSubCells (cs: SubCell list) (res: Resolution) (cvs: Canvas) =
        // Group by terminal coordinates
        cs
        |> List.groupBy (fun sc -> (sc.Pixel.Row, sc.Pixel.Col))
        |> List.iter (fun ((row, col), cells) ->
            // Build bit mask from all cells at this position
            let mask = 
                cells
                |> List.fold (fun acc cell ->
                    let bitPos = Resolution.getBitIndex res cell.SubX cell.SubY
                    acc ||| (1 <<< bitPos)
                ) 0
            
            // Get the character and set it
            let c = Resolution.getCharacter res mask
            SetCell { Row = row; Col = col} c cvs
        )
