namespace libtplot

open System


// I imagine I'll want to do some fancy formatting in the future, so let's put it in its own module even if the implementation is currently very simple.
module FloatFormat =
    let Multiple (ticks: float list): string list =
        // The simplest approach is to just yolo it and format it with `G` and let it choose fixed point
        // vs scientific
        // I can't stress enough that this is very poopoo, but I'm too lazy to make it better.
        // Ideal formatting cases:
        // - [ 0.9999232575641008; -0.9999232575641009] -> [ "0.9"; "-0.9" ] // 4 chars
        // - [ 12000; 13000 ] -> [ "12K"; "13K" ] // but if we have a 5 character allowance, is [ "12000"; "13000" ] more clear? maybe
        // - Problems when the precision of both ticks is too high for the "character allowance"
        // Thoughts:
        // - Do we even want to go with a "character allowance" API? I think UnicodePlots.jl just uses whatever `repr(:compact)` returns and then you just gotta live with the amount of space
        //     left for the plot itself
        // - Character allowance in the API allows us to control how much space the axes take, therefore allowing more resolution in the data region.
        // - Character allowance in the API means we have to figure out what to do when the character allowance and precision of the given values just don't work out.
        //     - E.g. how do you differentiate [ 130002.3; 130006.2 ] when you only have a character allowance of 4 or 5? Maybe ["13K+2"; "13K+6"] but it makes it confusing to mix with scientific notation.
        // - Too much effort, we'll just live with the shit that the general formatter gives us
        // - Should we maximize the character allowance? e.g. [0.9; -0.9] better or worse than [0.999; -0.999] if character allowance allows?
        // TODO: format each with the minimum amount of precision such that the ticks are unique.

        // The next easiest step if we don't have a character allowance is to do "g1", "g2", ... "gN" until all values are distinct. Maybe make N the top end of the decimal width/precision for a 128 bit decimal?

        ticks
        |> List.map(fun t -> t.ToString("G"))

    let FromScale (sc: ScaleConfig) =
        let min = sc.Min.ToString("G")
        let max = sc.Max.ToString("G")
        let maxChars = 
            [min; max]
            |> List.maxBy(fun s -> s.Length)
            |> String.length
        {| Min = min; Max = max; MaxChars = maxChars |}
