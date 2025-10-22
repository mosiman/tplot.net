

// GOAL: Canvas with basic rendering

open System;


module UnicodeMarkers =
    let FBlock = '█'
    let HBlockTop = '▀'
    let HBlockBot = '▄'
    let HBlockLeft = '▌'
    let HBlockRight = '▐'
    
    let QBlockBL = '▖'
    let QBlockBR = '▗'
    let QBlockTL = '▘'
    let QBlockTR = '▝'

    // └ ┘ ├ ┤ ┬ ┴ ┼
    let BoxH = '─'
    let BoxV = '│'
    let BoxCornerTL = '┌'
    let BoxCornerTR = '┐'
    let BoxCornerBL = '└'
    let BoxCornerBR = '┘'

    let BoxVHR = '├'
    let BoxVHL = '┤'
    let BoxHVB = '┬'
    let BoxHVT = '┴'
    let BoxHV = '┼'

type Canvas = char[,]

type PlotBounds = {
    MinX: float
    MaxX: float
    MinY: float
    MaxY: float
    Width: int   // terminal columns
    Height: int  // terminal rows
}

// Plot the data

let createCanvas (width: int) (height: int): Canvas =
    Array2D.create width height ' '

let setCell (x: int) (y: int) (c: char) (cvs: Canvas) =
    cvs[x,y] <- c

let drawBox (x: int) (y: int) (width: int) (height: int) (cvs: Canvas) =
    let boxCvs = createCanvas width height
    // Draw the box on boxCvx, then blit it on to the main canvas
    // Draw the corners first
    setCell 0 0 UnicodeMarkers.BoxCornerTL boxCvs
    setCell 0 (width - 1) UnicodeMarkers.BoxCornerTR boxCvs
    setCell (height - 1) 0 UnicodeMarkers.BoxCornerBL boxCvs
    setCell (height - 1) (width - 1) UnicodeMarkers.BoxCornerBR boxCvs

    // Draw the top/bottom edges
    for col in 1 .. (width - 2) do
        setCell 0 col UnicodeMarkers.BoxH boxCvs
        setCell (height - 1) col UnicodeMarkers.BoxH boxCvs

    // Draw the left/right edges
    for row in 1 .. (height - 2) do
        setCell row 0 UnicodeMarkers.BoxV boxCvs
        setCell row (width - 1) UnicodeMarkers.BoxV boxCvs

    Array2D.blit boxCvs 0 0 cvs x y width height

let cvs = createCanvas 10 10
drawBox 0 0 10 10 cvs
drawBox 2 2 3 3 cvs

let plotCanvas(c: Canvas) = 
    for row in 0 .. Array2D.length1 c - 1 do
        for col in 0 .. Array2D.length2 c - 1 do
            Console.Write $"{c[row,col]}"
        Console.Write "\n"
    ()

plotCanvas cvs
