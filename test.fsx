#r "libtplot/bin/Debug/net9.0/libtplot.dll"
#r "nuget: FSharp.Data, 6.6.0"

open System;
open libtplot;
open FSharp.Data;

Console.WriteLine "----- SPARKLINE AND BLITTING DEMO -----"

let slValues = [| 10.0; 15.0; 12.0; 20.0; 8.0; 10.0; 15.0; 12.0 |]
let slWidth = 10

let sparkLineCvs = Drawing.SparkLine 2 slWidth (Some Colors.yellow) slValues

let border = Drawing.Box 20 80 None

let sinXs = [-5. .. 0.1 .. 10.]
let sinYs = [ for x in sinXs do Math.Sin x ]

let sinplotDrawOps = 
    Plot.New ()
    |> Plot.withScatter (List.zip sinXs sinYs) (Some Colors.red)
    |> Plot.render 10 60

let drawOps1 =
    [
        yield! border
        yield! sparkLineCvs |> Canvas.TranslateDrawOps 1 1
        yield! sinplotDrawOps |> Canvas.TranslateDrawOps 5 3
    ]

Canvas.Paint (Canvas.New 20 80) drawOps1
|> Canvas.RenderAnsi
|> Console.WriteLine

// Try rendering some candles
let ltcusdt = 
    CsvFile.Load(__SOURCE_DIRECTORY__ + "/data/ltcusdt_15m_20230101_20230430.csv").Rows
    // |> Seq.take 200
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

let ltcusdtohlcv = 
    CsvFile.Load(__SOURCE_DIRECTORY__ + "/data/ltcusdt_15m_20230101_20230430.csv").Rows
    // |> Seq.take 200
    |> Seq.map(fun r ->
        {
            Timestamp = r.["timestamp"].AsDateTime()
            Open = r.["open"].AsFloat()
            High = r.["high"].AsFloat()
            Low = r.["low"].AsFloat()
            Close = r.["close"].AsFloat()
            Volume = r.["volume"].AsFloat()
        }
    )
    |> Seq.toList

Console.WriteLine "Got candles"

// Calculate moving averages
let maFast =
    ltcusdt
    |> List.windowed 25
    |> List.map( fun window ->
        let ts = (window |> List.last).Timestamp
        let avgClose = window |> List.averageBy(fun c -> c.Close)
        float ts.Ticks, avgClose
    )

// Calculate true range and plot bands
let truerange =
    ltcusdt
    |> List.windowed 2 // TR requires the prev close
    |> List.map (fun window ->
        let ts = float (window |> List.last).Timestamp.Ticks
        let c = window |> List.last // "current" candle
        let p = window |> List.head // "prev" candle
        let tr = List.max [ (c.High - c.Low); abs (c.High - p.Close); abs (c.Low - p.Close) ]
        ts, tr
    )

let calculateATR (tr: (float * float) list) (n: int) : (float * float) list =
    if List.length tr < n then
        []
    else
        let initialWindow = List.take n tr
        let initialATR = initialWindow |> List.map snd |> List.average
        let initialPoint = (fst (List.last initialWindow), initialATR)
        
        let remaining = List.skip n tr
        
        let folder ((prevATR, results): float * (float * float) list) ((timestamp, currentTR): float * float) =
            let currentATR = ((prevATR * float (n - 1)) + currentTR) / float n
            (currentATR, (timestamp, currentATR) :: results)
        
        let (_, atrResults) = List.fold folder (initialATR, [initialPoint]) remaining
        List.rev atrResults

let ltcusdtATR = calculateATR truerange 50

let calculateATRBandUpper (atr: (float * float) list) (bars: OHLC list) (upper: bool): (float * float) list =
    let atrMap = atr |> Map.ofList
    
    bars
    |> List.choose (fun bar ->
        let barTimestamp = float bar.Timestamp.Ticks
        match Map.tryFind barTimestamp atrMap with
        | Some atrValue ->
            let averagePrice = (bar.High + bar.Low + bar.Close) / 3.0
            match upper with
            | true -> Some (float bar.Timestamp.Ticks, averagePrice + (7.0 * atrValue))
            | false -> Some (float bar.Timestamp.Ticks, averagePrice - (7.0 * atrValue))
        | None -> None
    )

let ltcusdtATRUpper = calculateATRBandUpper ltcusdtATR ltcusdt true
let ltcusdtATRLower = calculateATRBandUpper ltcusdtATR ltcusdt false

// Different y-axis widths
let ltcusdtATRUpperBIG = 
    calculateATRBandUpper ltcusdtATR ltcusdt true
    |> List.map (fun (x,y) ->
        x, y * 100.0
    )

let randomCols(n: int) = ltcusdt |> List.sortBy(fun _ -> Random().Next()) |> List.map(fun c -> float c.Timestamp.Ticks) |> List.take n
let highlightColorGreen = Rgb (69uy,92uy,45uy)
let highlightColorRed = Rgb (122uy,47uy,65uy)

let candleDrawOps = 
    Plot.New()
    |> Plot.asTimeSeries
    |> Plot.withCandlesticks ltcusdt
    |> Plot.withScatter ltcusdtATRUpper (Some Colors.cyan)
    |> Plot.withScatter ltcusdtATRLower (Some Colors.magenta)
    |> Plot.withColumnHighlight (randomCols 5) (Some highlightColorGreen)
    |> Plot.withColumnHighlight (randomCols 3) (Some highlightColorRed)
    |> Plot.render 20 80
    |> Canvas.Paint (Canvas.New 20 80)
    |> Canvas.RenderAnsi
    |> Console.WriteLine

let volrender = 
    Plot.New()
    |> Plot.asTimeSeries
    |> Plot.withVolume ltcusdtohlcv
    |> Plot.render 20 80

// Find elements outside of 20 80
let badOps =
    volrender
    |> List.filter(fun op -> op.Pixel.Col < 0 || op.Pixel.Col > 80 || op.Pixel.Row < 0 || op.Pixel.Row > 20)
printfn "Bad volume render ops: %A" badOps

Layout.VStack {
        Plots = [
            Layout.Plot (Plot.New() |> Plot.asTimeSeries |> Plot.withCandlesticks ltcusdt |> Plot.withScatter ltcusdtATRUpper (Some Colors.cyan))
            Layout.Plot (Plot.New() |> Plot.asTimeSeries |> Plot.withVolume ltcusdtohlcv)
            Layout.Plot (Plot.New() |> Plot.asTimeSeries |> Plot.withScatter ltcusdtATRUpper (Some Colors.cyan))
        ]
        Weights = [0.5; 0.25; 0.25]
        ShareXAxis = true
}
|> Layout.Render 40 120
|> Canvas.Paint (Canvas.New 40 120)
|> Canvas.RenderAnsi
|> Console.WriteLine


// let windowStart = new DateTime(2023,1,14,14,29,11);
// let windowEnd = new DateTime(2023,1,17,3,50,50);

let windowStart = new DateTime(2023,1,7,8,37,30);
let windowEnd = new DateTime(2023,1,7,13,7,30);

printfn "Window start: %A" windowStart
printfn "Window end: %A" windowEnd
printfn "ltcusdt first: %A" (ltcusdt |> List.head)
printfn "ltcusdt last: %A" (ltcusdt |> List.last)

let filteredLtcusdt = ltcusdt |> List.filter(fun x -> x.Timestamp >= windowStart && x.Timestamp <= windowEnd)
let filteredLtcusdtohlcv = ltcusdtohlcv |> List.filter(fun x -> x.Timestamp >= windowStart && x.Timestamp <= windowEnd)


Plot.New()
|> Plot.asTimeSeries
|> Plot.withCandlesticks (ltcusdt |> List.filter(fun x -> x.Timestamp >= windowStart && x.Timestamp <= windowEnd))
|> Plot.withLines (maFast |> List.filter(fun x -> (fst x) >= (float)windowStart.Ticks && (fst x) <= (float)windowEnd.Ticks)) (Some Colors.cyan)
// |> Plot.withColumnHighlight (randomCols 5) (Some highlightColorGreen)
// |> Plot.withColumnHighlight (randomCols 3) (Some highlightColorRed)
|> Plot.render 20 80
|> Canvas.Paint (Canvas.New 20 80)
|> Canvas.RenderAnsi
|> Console.WriteLine

Layout.VStack {
        Plots = [
            Layout.Plot (Plot.New() |> Plot.asTimeSeries |> Plot.withCandlesticks filteredLtcusdt)
            Layout.Plot (Plot.New() |> Plot.asTimeSeries |> Plot.withVolume filteredLtcusdtohlcv)
        ]
        Weights = [0.75; 0.25]
        ShareXAxis = true
}
|> Layout.Render 40 120
|> Canvas.Paint (Canvas.New 40 120)
|> Canvas.RenderAnsi
|> Console.WriteLine

Layout.Plot (Plot.New() |> Plot.asTimeSeries |> Plot.withCandlesticks filteredLtcusdt)
|> Layout.Render 40 120
|> Canvas.Paint (Canvas.New 40 120)
|> Canvas.RenderAnsi
|> Console.WriteLine
