#!/usr/bin/env -S dotnet fsi

open System
open System.Diagnostics
open System.IO

let runProcess (fileName: string) (args: string list) (workingDir: string option) : int =
    let psi = ProcessStartInfo()
    psi.FileName <- fileName
    for a in args do
        psi.ArgumentList.Add(a)
    psi.UseShellExecute <- false
    psi.RedirectStandardOutput <- true
    psi.RedirectStandardError <- true
    match workingDir with
    | Some wd -> psi.WorkingDirectory <- wd
    | None -> ()
    use p = Process.Start(psi)
    p.StandardOutput.ReadToEnd() |> ignore
    p.StandardError.ReadToEnd() |> ignore
    p.WaitForExit()
    p.ExitCode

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
            | x :: _ -> if Path.IsPathRooted(x) then x else Path.Combine(scriptDir, x)
            | [] -> Path.Combine(scriptDir, "Александр-A4P.twee")

        let outputPdf =
            match argsList with
            | _ :: y :: _ -> if Path.IsPathRooted(y) then y else Path.Combine(scriptDir, y)
            | _ -> Path.Combine(scriptDir, "Александр-gordian.pdf")

        if not (File.Exists(inputTwee)) then
            eprintfn "Error: input file not found: %s" inputTwee
            Environment.Exit(1)

        let cookieJar = Path.GetTempFileName()
        try
            printfn "[1/3] Fetching session from https://gordianbook.art/load-json ..."
            let code1 =
                runProcess "curl" [
                    "-sS"; "-L"
                    "-c"; cookieJar
                    "https://gordianbook.art/load-json"
                    "-o"; "/dev/null"
                ] None
            if code1 <> 0 then
                eprintfn "curl (step 1) failed with exit code %d" code1
                Environment.Exit(1)

            printfn "[2/3] Uploading '%s' to https://gordianbook.art/gordian.php ..." inputTwee
            let filename = Path.GetFileName(inputTwee)
            let formFileValue = sprintf "@%s;type=application/octet-stream;filename=%s" inputTwee filename
            let code2 =
                runProcess "curl" [
                    "-sS"; "-L"
                    "-b"; cookieJar
                    "-c"; cookieJar
                    "-X"; "POST"
                    "https://gordianbook.art/gordian.php"
                    "-H"; "Origin: https://gordianbook.art"
                    "-H"; "Referer: https://gordianbook.art/load-json"
                    "-F"; "mode=import-json"
                    "-F"; "story-json="
                    "-F"; (sprintf "story-json-upload=%s" formFileValue)
                ] None
            if code2 <> 0 then
                eprintfn "Warning: curl upload exited with code %d (continuing to try download)..." code2

            printfn "[3/3] Downloading PDF from https://gordianbook.art/pdf ..."
            let code3 =
                runProcess "curl" [
                    "-sS"; "-L"
                    "-b"; cookieJar
                    "https://gordianbook.art/pdf"
                    "-o"; outputPdf
                ] None
            if code3 <> 0 then
                eprintfn "curl (step 3) failed with exit code %d" code3
                Environment.Exit(1)

            if File.Exists(outputPdf) then
                printfn "Done: %s" outputPdf
            else
                eprintfn "Error: output file was not created: %s" outputPdf
                Environment.Exit(1)
        finally
            try File.Delete(cookieJar) with _ -> ()
    with ex ->
        eprintfn "Error: %s" ex.Message
        Environment.Exit(1)