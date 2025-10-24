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

Canvas.Render cvs
