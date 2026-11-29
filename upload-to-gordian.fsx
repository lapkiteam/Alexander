#!/usr/bin/env -S dotnet fsi

open System
open System.IO
open System.Net
open System.Net.Http
open System.Net.Http.Headers
open System.Threading.Tasks

module Helpers =
    let getResult (task: Task<_>) =
        task.GetAwaiter().GetResult()

    let getResult' (task: Task) =
        task.GetAwaiter().GetResult()

open Helpers

module GordianBookApi =
    let fetchSession (http: HttpClient) =
        use response =
            http.GetAsync "https://gordianbook.art/load-json"
            |> getResult
        response.EnsureSuccessStatusCode() |> ignore

    let upload inputTwee (http: HttpClient) =
        use form = new MultipartFormDataContent()
        form.Add(new StringContent "import-json", "mode")
        form.Add(new StringContent "", "story-json")

        use fileStream = File.OpenRead inputTwee
        use fileContent = new StreamContent(fileStream)
        fileContent.Headers.ContentType <-
            MediaTypeHeaderValue "application/octet-stream"
        form.Add(
            fileContent,
            "story-json-upload",
            Path.GetFileName inputTwee
        )

        use response =
            http.PostAsync("https://gordianbook.art/gordian.php", form)
            |> getResult
        if not response.IsSuccessStatusCode then
            eprintfn "Warning: upload returned HTTP %d (continuing to try download)..."
                (int response.StatusCode)

    let downloadPdf outputPdf (http: HttpClient) =
        use response =
            http.GetAsync(
                "https://gordianbook.art/pdf",
                HttpCompletionOption.ResponseHeadersRead
            )
            |> getResult
        response.EnsureSuccessStatusCode() |> ignore

        use responseStream =
            response.Content.ReadAsStreamAsync()
            |> getResult
        use outputStream = File.Create outputPdf
        responseStream.CopyToAsync outputStream |> getResult'

    let convert outputPdfPath inputTweePath =
        let handler = new HttpClientHandler()
        handler.CookieContainer <- CookieContainer()
        handler.AllowAutoRedirect <- true

        use http = new HttpClient(handler)
        http.DefaultRequestHeaders.Add(
            "Origin",
            "https://gordianbook.art"
        )
        http.DefaultRequestHeaders.TryAddWithoutValidation(
            "Referer",
            "https://gordianbook.art/load-json"
        ) |> ignore

        printfn "[1/3] Fetching session from https://gordianbook.art/load-json ..."

        fetchSession http

        printfn "[2/3] Uploading '%s' to https://gordianbook.art/gordian.php ..." inputTweePath
        try
            upload inputTweePath http
        with ex ->
            eprintfn "Warning: upload failed: %s (continuing to try download)..."
                ex.Message

        printfn "[3/3] Downloading PDF from https://gordianbook.art/pdf ..."

        downloadPdf outputPdfPath http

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
