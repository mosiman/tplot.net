namespace libtplot

// Point refers to a "mathematical" point on an XY cartesian plane
type Point = { X: float; Y: float }

// Pixel refers to a specific terminal cell determined by row / column
// Note that rows increases in the downwards direction
// Note that the convention for matrices is to index by [row,col] whereas a
//     a mathematical point is often indexed [x,y] (swapped)
type Pixel = { Row: int; Col: int}

type ScaleConfig = {
    Min: float // used to scale the input data to the axis.
    Max: float
}

type DataRegion = {
    Width: int // terminal columns
    Height: int // terminal rows
    XScale: ScaleConfig
    YScale: ScaleConfig
}

type SubCell = {
    Pixel: Pixel
    SubX: int // Sub-position depending on the resolution: standard, dual, quad, etc
    SubY: int // SubX, SubY follow "cartesian domain" (y is upwards) but is not a Point because they are ints.
}


type SparkLine = {
    Values: float[]
    Width: int
}
