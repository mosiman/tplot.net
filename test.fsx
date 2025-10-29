#r "libtplot/bin/Debug/net9.0/libtplot.dll"
#r "nuget: FSharp.Data, 6.6.0"

open System;
open libtplot;
open FSharp.Data;

Console.WriteLine "----- SPARKLINE AND BLITTING DEMO -----"

let slValues = [| 10.0; 15.0; 12.0; 20.0; 8.0; 10.0; 15.0; 12.0 |]
let slWidth = 10

let sparkLineCvs = Drawing.SparkLine slValues slWidth

let border = Drawing.Box 20 80

let sinXs = [-5. .. 0.1 .. 10.]
let sinYs = [ for x in sinXs do Math.Sin x ]

let sinplotDrawOps = Drawing.ScatterPlot 10 60 sinXs sinYs

let drawOps1 =
    [
        yield! border
        yield! sparkLineCvs |> Canvas.TranslateDrawOps 1 1
        yield! sinplotDrawOps |> Canvas.TranslateDrawOps 5 3
    ]


let cvs1 =
    drawOps1
    |> List.fold (fun canvas op ->
        Canvas.SetCell op.Pixel op.Char canvas
    ) (Canvas.New 20 80)

Canvas.Render cvs1


// Try rendering some candles
let ltcusdt = 
    CsvFile.Load(__SOURCE_DIRECTORY__ + "/data/ltcusdt_15m_20230101_20230430.csv").Rows
    |> Seq.take 100
    |> Seq.map(fun r ->
        {
            Timestamp = r.["timestamp"].AsDateTime()
            Open = r.["open"].AsFloat()
            High = r.["high"].AsFloat()
            Low = r.["low"].AsFloat()
            Close = r.["close"].AsFloat()
        }
    )
    |> Seq.toList

Console.WriteLine "Got candles"

Drawing.CandlestickPlot 20 80 ltcusdt
|> List.fold (fun canvas op ->
    Canvas.SetCell op.Pixel op.Char canvas
) (Canvas.New 20 80)
|> Canvas.Render


