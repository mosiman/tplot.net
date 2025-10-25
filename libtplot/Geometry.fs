namespace libtplot

[<RequireQualifiedAccess>]
module Geometry =
    let Bresenham (x0: int) (y0: int) (x1: int) (y1: int): (int * int) list =
        // Pretty much a copy+paste from wikipedia, mutations and all
        let plotLineLow x0 y0 x1 y1 =
            let result = ResizeArray<int*int>()
            let dx = x1 - x0
            let dy = abs (y1 - y0)
            let yi = sign (y1 - y0)
            let mutable D = 2 * dy - dx
            let mutable y = y0

            for xi in [x0 .. x1] do
                result.Add(xi, y)
                if D > 0 then
                    y <- y + yi
                    D <- D + 2 * (dy - dx)
                else
                    D <- D + 2 * dy
            result

        let plotLineHigh x0 y0 x1 y1 =
            let result = ResizeArray<int*int>()
            let dx = abs (x1 - x0)
            let dy = y1 - y0
            let xi = sign (x1 - x0)
            let mutable D = 2 * dx - dy
            let mutable x = x0

            for yi in [y0 .. y1] do
                result.Add(x, yi)
                if D > 0 then
                    x <- x + xi
                    D <- D + 2 * (dx - dy)
                else
                    D <- D + 2 * dx
            result
            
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
        
