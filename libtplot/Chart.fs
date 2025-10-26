namespace libtplot

open System;

[<RequireQualifiedAccess>]
module Chart =
    // Note: x,y are in cartesian, they will be translated to terminal domain.
    // Returns None if the input coordinates fall outside the plot region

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


