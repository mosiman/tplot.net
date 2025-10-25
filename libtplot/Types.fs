namespace libtplot

type AxisConfig = {
    Min: float // used to scale the input data to the axis.
    Max: float
}

type PlotRegion = {
    Width: int // terminal columns
    Height: int // terminal rows
    XAxis: AxisConfig
    YAxis: AxisConfig
}

type SubCell = {
    Col: int // terminal column (x)
    Row: int // terminal row (-y)
    SubX: int // Sub-position depending on the resolution: standard, dual, quad, etc
    SubY: int
}


type SparkLine = {
    Values: float[]
    Width: int
}
