namespace libtplot

module Colors =
    let black = Rgb(0uy, 0uy, 0uy)
    let white = Rgb(255uy, 255uy, 255uy)
    let red = Rgb(255uy, 0uy, 0uy)
    let green = Rgb(0uy, 255uy, 0uy)
    let blue = Rgb(0uy, 0uy, 255uy)
    let yellow = Rgb(255uy, 255uy, 0uy)
    let cyan = Rgb(0uy, 255uy, 255uy)
    let magenta = Rgb(255uy, 0uy, 255uy)

    // TODO? Render functions for Terminal.Gui, spectre.console, etc
    let RenderANSI (fg: Color option) (bg: Color option) (char: char): string =
        // Render the given character with fg/bg to an ANSI string
        // If the colors are none, use the terminal default (i.e., don't do anything)
        // TODO some sort of ANSI module? should the ansi module be designed in a way that makes it easy to swap in ncurses or notcurses?
        let colorToANSI (color: Color) (isBackground: bool) =
            match color with
            | Rgb(r, g, b) ->
                let code = if isBackground then 48 else 38
                sprintf "\x1b[%d;2;%d;%d;%dm" code r g b
        
        let fgCode = fg |> Option.map (fun c -> colorToANSI c false) |> Option.defaultValue ""
        let bgCode = bg |> Option.map (fun c -> colorToANSI c true) |> Option.defaultValue ""
        let resetCode = "\x1b[0m"
        
        sprintf "%s%s%c%s" fgCode bgCode char resetCode
