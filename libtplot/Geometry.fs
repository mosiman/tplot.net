namespace libtplot

open System;

[<RequireQualifiedAccess>]
module Geometry =
    let Bresenham (p0: Pixel) (p1: Pixel): Pixel list =
        // Pretty much a copy+paste from wikipedia, mutations and all
        let plotLineLow x0 y0 x1 y1 =
            let result = ResizeArray<Pixel>()
            let dx = x1 - x0
            let dy = abs (y1 - y0)
            let yi = sign (y1 - y0)
            let mutable D = 2 * dy - dx
            let mutable y = y0

            for xi in [x0 .. x1] do
                result.Add {Row = y; Col = xi}
                if D > 0 then
                    y <- y + yi
                    D <- D + 2 * (dy - dx)
                else
                    D <- D + 2 * dy
            result

        let plotLineHigh x0 y0 x1 y1 =
            let result = ResizeArray<Pixel>()
            let dx = abs (x1 - x0)
            let dy = y1 - y0
            let xi = sign (x1 - x0)
            let mutable D = 2 * dx - dy
            let mutable x = x0

            for yi in [y0 .. y1] do
                result.Add {Row = yi; Col = x}
                if D > 0 then
                    x <- x + xi
                    D <- D + 2 * (dx - dy)
                else
                    D <- D + 2 * dx
            result

        let x0 = p0.Col
        let y0 = p0.Row
        let x1 = p1.Col
        let y1 = p1.Row
            
        let distX = abs (x1 - x0)
        let distY = abs (y1 - y0)
        let backwardsX = x0 > x1
        let backwardsY = y0 > y1

        let stepAlongX = distY < distX

        match stepAlongX, backwardsX, backwardsY with
        | true, true, _ ->
            let pts = plotLineLow x1 y1 x0 y0
            pts.ToArray() |> Array.rev |> List.ofArray
        | true, false, _ ->
            let pts = plotLineLow x0 y0 x1 y1
            pts.ToArray() |> List.ofArray
        | false, _, true ->
            let pts = plotLineHigh x1 y1 x0 y0
            pts.ToArray() |> Array.rev |> List.ofArray
        | false, _, false ->
            let pts = plotLineHigh x0 y0 x1 y1
            pts.ToArray() |> List.ofArray

    let BresenhamSubcell (res: Resolution) (p0: SubCell) (p1: SubCell): SubCell list =
        // Make use of the existing bresenham implementation by converting subcells into pixel space and then back.
        let (subWidth, subHeight) = Resolution.resolutionDimensions res

        let p0': Pixel = {Row = (p0.Pixel.Row * subHeight) + p0.SubY; Col = (p0.Pixel.Col * subWidth) + p0.SubX} // is SubX increasing right, SubY increasing down?
        let p1': Pixel = {Row = (p1.Pixel.Row * subHeight) + p1.SubY; Col = (p1.Pixel.Col * subWidth) + p1.SubX} // is SubX increasing right, SubY increasing down?

        let l' = Bresenham p0' p1'

        // Convert back to subcell space
        // possibly worth moving this to its own function?

        let l = [
            for p' in l' do
                let row = p'.Row / subHeight
                let subY = p'.Row % subHeight
                let col = p'.Col / subWidth
                let subX = p'.Col % subWidth

                { Pixel = {Row = row; Col = col}; SubX = subX; SubY = subY}
        ]

        l
        
    let PointToPixel (region: DataRegion) (res: Resolution) (p: Point): SubCell option = 
        let x = p.X
        let y = p.Y
        if x > region.XScale.Max || x < region.XScale.Min || y > region.YScale.Max || y < region.YScale.Min then
            None
        else
            let (subWidth, subHeight) = Resolution.resolutionDimensions res
            
            // Shift to origin
            let shiftedX = x - region.XScale.Min
            let shiftedY = y - region.YScale.Min

            // Total sub-pixels available
            let totalSubX = subWidth * region.Width
            let totalSubY = subHeight * region.Height

            // Scale to sub-pixel coordinates [0, total-1]
            let scaledSubX = float(totalSubX - 1) * (shiftedX / (region.XScale.Max - region.XScale.Min))
            let scaledSubY = float(totalSubY - 1) * (shiftedY / (region.YScale.Max - region.YScale.Min))

            // Convert to integer sub-pixel coords and clamp to valid range
            let subX = min (totalSubX - 1) (max 0 (int(Math.Round scaledSubX)))
            let subY = min (totalSubY - 1) (max 0 (int(Math.Round scaledSubY)))

            // Flip Y (terminal coords have Y increasing downward)
            let flippedSubY = totalSubY - 1 - subY

            // Extract terminal cell and sub-cell position
            let cellCol = subX / subWidth
            let cellRow = flippedSubY / subHeight
            let cellSubX = subX % subWidth
            let cellSubY = flippedSubY % subHeight

            Some {Pixel = {Row = cellRow; Col = cellCol} ; SubX = cellSubX; SubY = cellSubY }
