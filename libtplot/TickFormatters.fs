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

        let maxPrecision = 16
        let rec findMinPrecision prec maxPrecision =
            let formattedTicks =
                ticks
                |> List.map(fun t -> t.ToString $"G{prec}" )

            if prec >= maxPrecision then
                formattedTicks
            else if ticks.Length = (formattedTicks |> List.distinct |> List.length) then
                formattedTicks
            else
                findMinPrecision (prec + 1) maxPrecision

        findMinPrecision 1 maxPrecision

    let FromScaleTime (sc: ScaleConfig) =
        // Uses different formats depending on the span
        let tspan = TimeSpan.FromMicroseconds (int64 (sc.Max - sc.Min))

        let fmt(tick: float) = 
            match tspan with
            | s when s < TimeSpan.FromDays 1 ->
                System.DateTime(int64 tick).ToString "HH:mm"
            | s when s < TimeSpan.FromDays 7 ->
                System.DateTime(int64 tick).ToString "ddd HH:mm"
            | s when s < TimeSpan.FromDays 365 ->
                System.DateTime(int64 tick).ToString "MMM dd"
            | s when s >= TimeSpan.FromDays 365 ->
                System.DateTime(int64 tick).ToString "yyyy-MM-dd"
            | _ ->
                System.DateTime(int64 tick).ToString()

        let minStr = fmt sc.Min
        let maxStr = fmt sc.Max
        let maxChars = [minStr; maxStr] |> List.map(fun s -> s.Length) |> List.max

        {| Min = minStr; Max = maxStr; MaxChars = maxChars |}
        

    let FromScaleFloat (sc: ScaleConfig) =
        let sciPrecThreshold = 6 // if prec > sciPrecThreshold, switch to scientific rep.
        let maxPrecision = 16

        let rec findMinPrecision prec maxPrecision =
            let fpMin = sc.Min.ToString $"F{prec}"
            let fpMax = sc.Max.ToString $"F{prec}"

            let sciMin = sc.Min.ToString $"E{prec}"
            let sciMax = sc.Max.ToString $"E{prec}"

            let fpMaxChars = 
                [fpMin; fpMax]
                |> List.maxBy(fun s -> s.Length)
                |> String.length

            let sciMaxChars =
                [sciMin; sciMax]
                |> List.maxBy(fun s -> s.Length)
                |> String.length

            if prec >= maxPrecision then // give up. Prefer fixed point
                {| Min = fpMin; Max = fpMax; MaxChars = fpMaxChars |}
            else if fpMin <> fpMax then // if min and max are the same, prec is not high enough. Note, preferred over sci.
                {| Min = fpMin; Max = fpMax; MaxChars = fpMaxChars |}
            else if (prec > sciPrecThreshold) && (sciMin <> sciMax) then // if min and max are the same, prec is not high enough.
                {| Min = sciMin; Max = sciMax; MaxChars = sciMaxChars |}
            else
                findMinPrecision (prec + 1) maxPrecision

        findMinPrecision 0 maxPrecision
