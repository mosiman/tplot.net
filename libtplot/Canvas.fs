namespace libtplot

open System;

type Canvas = char[,]

[<RequireQualifiedAccess>]
module Canvas =
    let New (height: int) (width: int): Canvas =
        Array2D.create height width ' '

    let Paint (cvs: Canvas) (ops: DrawOp list) =
        // TODO: benchmark against mutable SetCell
        let SetCell (p: Pixel) (c: char) (cvs: Canvas): Canvas =
            let cvs' =  Array2D.copy cvs
            cvs'[p.Row,p.Col] <- c
            cvs'

        ops
        |> List.fold (fun canvas op ->
            SetCell op.Pixel op.Char canvas
        ) cvs

    let TranslateDrawOps (rows: int) (cols: int) (drawOps: DrawOp list): DrawOp list =
        drawOps
        |> List.map(fun op ->
            let translatedPixel = {op.Pixel with Row = op.Pixel.Row + rows; Col = op.Pixel.Col + cols}
            { op with Pixel = translatedPixel }
        )

    let Render (cvs: Canvas) =
        Console.WriteLine " 01234567890123456789"
        for row in 0 .. Array2D.length1 cvs - 1 do
            Console.Write $"{row % 10}"
            for col in 0 .. Array2D.length2 cvs - 1 do
                Console.Write $"{cvs[row,col]}"
            Console.Write "\n"
        Console.WriteLine " 01234567890123456789"
        ()

    let DrawSubCells (cs: SubCell list) (res: Resolution): DrawOp list =
        // Tricky part here is that we need to group the subcells by cell, and then use some
        // bit bashing to find the correct unicode character that corresponds to the sum of the subcells
        cs
        |> List.groupBy (fun sc -> (sc.Pixel.Row, sc.Pixel.Col))
        |> List.map (fun ((row, col), cells) ->
            // Build bit mask from all cells at this position
            let mask = 
                cells
                |> List.fold (fun acc cell ->
                    let bitPos = Resolution.getBitIndex res cell.SubX cell.SubY
                    acc ||| (1 <<< bitPos)
                ) 0
            
            // Get the character and set it
            let c = Resolution.getCharacter res mask
            {Pixel = {Row = row; Col = col}; Char = c; Foreground = None; Background = None}
        )
