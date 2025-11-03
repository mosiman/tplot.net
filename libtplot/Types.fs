namespace libtplot

// Point refers to a "mathematical" point on an XY cartesian plane
type Point = { X: float; Y: float }

// Pixel refers to a specific terminal cell determined by row / column
// Note that rows increases in the downwards direction
// Note that the convention for matrices is to index by [row,col] whereas a
//     a mathematical point is often indexed [x,y] (swapped)
type Pixel = { Row: int; Col: int}

type Color =
    | Rgb of byte * byte * byte

type DrawOp = { Pixel: Pixel; Char: char; Foreground: Color option; Background: Color option}

[<RequireQualifiedAccess>]
module DrawOp =
    let New (pixel: Pixel) (char: char): DrawOp =
        {Pixel = pixel; Char = char; Foreground = None; Background = None}

    let WithForeground (color: Color option) (op: DrawOp): DrawOp =
        {op with Foreground = color}

    let WithBackground (color: Color option) (op: DrawOp): DrawOp =
        {op with Background = color}

type OHLC = {
    Timestamp: System.DateTime
    Open: float
    High: float
    Low: float
    Close: float
}

type Region = {
    Row: int
    Col: int
    Height: int
    Width: int
}

type PlotRegion = {
    Total: Region
    YAxis: Region
    XAxis: Region
    Data: Region
}

type ScaleConfig = {
    Min: float // used to scale the input data to the axis.
    Max: float
}

type AxisConfig = {
    Show: bool
    // Ticks: TickConfig
    // down the line, maybe axis title or break or something
}

// Purely for points -> pixels
type DataRegion = {
    Width: int // terminal columns
    Height: int // terminal rows
    XScale: ScaleConfig
    YScale: ScaleConfig
}

// Plot includes space for ticks, axes and stuff
// type Plot = {
//     Width: int
//     Height: int
//     DataRegion: DataRegion // Because DataRegion needs its own width/height, we need a good constructor for plots.
//     // Title: string option // TODO
//     XAxis: AxisConfig
//     YAxis: AxisConfig
// }

type SubCell = {
    Pixel: Pixel
    SubX: int // Sub-position depending on the resolution: standard, dual, quad, etc
    SubY: int // SubX, SubY follow "cartesian domain" (y is upwards) but is not a Point because they are ints.
}


type SparkLine = {
    Values: float[]
    Width: int
}
