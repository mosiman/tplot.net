#r "libtplot/bin/Debug/net9.0/libtplot.dll"
open System;
open libtplot;

Console.WriteLine "----- SPARKLINE AND BLITTING DEMO -----"

let slValues = [| 10.0; 15.0; 12.0; 20.0; 8.0; 10.0; 15.0; 12.0 |]
let slWidth = 10

let sparkLineCvs = Drawing.SparkLine slValues slWidth

let cvs = Canvas.New 20 40
let border = Drawing.Box 20 40

Canvas.Blit border 0 0 cvs
Canvas.Blit sparkLineCvs 1 1 cvs


let sinplotregion: PlotRegion = {
    Width = 18
    Height = 10
    XAxis = { Min = 0.; Max = 10. }
    YAxis = { Min = -1.; Max = 1. }
}

let sinXs = [0. .. 0.1 .. 10.]
let sinYs = [ for x in sinXs do Math.Sin x ]
let sinPts = List.zip sinXs sinYs

let sinplotbox = Drawing.Box (sinplotregion.Height + 2) (sinplotregion.Width + 2)
Canvas.Blit sinplotbox 4 2 cvs

let sinplotcvs = Canvas.New 10 18

// Choose resolution
let res = Braille  // or Quad, Sextant

// Convert points to SubCells
let subCells = 
    sinPts
    |> List.choose (fun (x, y) ->
        Chart.ScalePointToPlot sinplotregion res x y
    )

Canvas.SetSubCells subCells res sinplotcvs

Canvas.Blit sinplotcvs 5 3 cvs

Canvas.Render cvs
