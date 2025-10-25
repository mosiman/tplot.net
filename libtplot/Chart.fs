namespace libtplot

open System;

[<RequireQualifiedAccess>]
module Chart =
    // Note: x,y are in cartesian, they will be translated to terminal domain.
    // Returns None if the input coordinates fall outside the plot region

    let PointToPixel (region: DataRegion) (res: Resolution) (p: Point): SubCell option = 
        let x = p.X
        let y = p.Y
        if x > region.XAxis.Max || x < region.XAxis.Min || y > region.YAxis.Max || y < region.YAxis.Min then
            None
        else
            let (subWidth, subHeight) = Resolution.resolutionDimensions res
            
            // Shift to origin
            let shiftedX = x - region.XAxis.Min
            let shiftedY = y - region.YAxis.Min

            // Total sub-pixels available
            let totalSubX = subWidth * region.Width
            let totalSubY = subHeight * region.Height

            // Scale to sub-pixel coordinates [0, total-1]
            let scaledSubX = float(totalSubX - 1) * (shiftedX / (region.XAxis.Max - region.XAxis.Min))
            let scaledSubY = float(totalSubY - 1) * (shiftedY / (region.YAxis.Max - region.YAxis.Min))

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
