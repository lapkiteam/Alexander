#!/usr/bin/env -S dotnet fsi
#load "./src/GordianBookApi.fsx"

open System
open System.IO

open GordianBookApi

do
    try
        let scriptDir = __SOURCE_DIRECTORY__
        // fsi.CommandLineArgs: [| script.fsx; arg1; arg2; ... |]
        let argsList =
            fsi.CommandLineArgs
            |> Array.skip 1
            |> Array.toList

        let inputTwee =
            match argsList with
            | x :: _ ->
                if Path.IsPathRooted x then
                    x
                else
                    Path.Combine(scriptDir, x)
            | [] ->
                Path.Combine(scriptDir, "Александр-A4P.twee")

        let outputPdf =
            match argsList with
            | _ :: y :: _ ->
                if Path.IsPathRooted y then
                    y
                else
                    Path.Combine(scriptDir, y)
            | _ ->
                Path.Combine(scriptDir, "Александр-gordian.pdf")

        if not (File.Exists inputTwee) then
            eprintfn "Error: input file not found: %s" inputTwee
            Environment.Exit 1

        GordianBookApi.convert outputPdf inputTwee

        if File.Exists outputPdf then
            printfn "Done: %s" outputPdf
        else
            eprintfn "Error: output file was not created: %s" outputPdf
            Environment.Exit 1
    with ex ->
        eprintfn "Error: %s" ex.Message
        Environment.Exit 1
