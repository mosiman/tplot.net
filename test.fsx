#r "libtplot/bin/Debug/net9.0/libtplot.dll"
open System;
open libtplot;

Console.WriteLine "----- SPARKLINE AND BLITTING DEMO -----"

let slValues = [| 10.0; 15.0; 12.0; 20.0; 8.0; 10.0; 15.0; 12.0 |]
let slWidth = 10

let sparkLineCvs = Drawing.SparkLine slValues slWidth

let border = Drawing.Box 20 40

let sinXs = [-5. .. 0.1 .. 10.]
let sinYs = [ for x in sinXs do Math.Sin x ]

let sinplotcvs = Drawing.ScatterPlot 10 30 sinXs sinYs

let cvs =
    Canvas.New 20 40
    |> Canvas.Blit border {Row = 0; Col = 0}
    |> Canvas.Blit sparkLineCvs { Row = 1; Col = 1 }
    |> Canvas.Blit sinplotcvs {Row = 5; Col = 3}

Canvas.Render cvs
