namespace libtplot

open System;

type Cell = {
    Char: char
    Foreground: Color option
    Background: Color option
}
type Canvas = Cell[,]

[<RequireQualifiedAccess>]
module Canvas =
    let New (height: int) (width: int): Canvas =
        Array2D.create height width {Char = ' '; Foreground = None; Background = None}

    let Paint (cvs: Canvas) (ops: DrawOp list) =
        // TODO: benchmark against mutable SetCell
        let SetCellMutable (op: DrawOp) (cvs: Canvas) =
            // TODO: we may need to be fancy with drawOps in the future
            // E.g. two different braille characters that can be combined? How do the colours combine?
            // E.g. if we set a background line, we need to make sure we don't overwrite the foreground chars.
            let current = cvs[op.Pixel.Row,op.Pixel.Col]
            // If op is a highlight (char = ' '; background is some), then we need to highlight the existing row and not overwrite the char.
            match (op.Char, op.Foreground, op.Background) with
            | ' ', _, Some x -> cvs[op.Pixel.Row, op.Pixel.Col] <- {current with Background = op.Background}
            | _, _, _ -> cvs[op.Pixel.Row,op.Pixel.Col] <- {Char = op.Char; Foreground = op.Foreground; Background = op.Background}

        let mutable cvs' = Array2D.copy cvs

        for op in ops do
            SetCellMutable op cvs'
        cvs'

    let TranslateDrawOps (rows: int) (cols: int) (drawOps: DrawOp list): DrawOp list =
        drawOps
        |> List.map(fun op ->
            let translatedPixel = {op.Pixel with Row = op.Pixel.Row + rows; Col = op.Pixel.Col + cols}
            { op with Pixel = translatedPixel }
        )

    let RenderAnsi (cvs: Canvas): string =
        let sb = new Text.StringBuilder() // TODO: get upper bound of sb characters using cvs dimensions + assuming fg/bg/reset for each char
        for row in 0 .. Array2D.length1 cvs - 1 do
            for col in 0 .. Array2D.length2 cvs - 1 do
                let cell = cvs[row,col]
                sb.Append (Colors.RenderANSI cell.Foreground cell.Background cell.Char) |> ignore
            sb.Append "\n" |> ignore
        sb.ToString()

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
