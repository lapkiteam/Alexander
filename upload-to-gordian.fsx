#!/usr/bin/env -S dotnet fsi

open System
open System.IO
open System.Net
open System.Net.Http
open System.Net.Http.Headers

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

        let handler = new HttpClientHandler()
        handler.CookieContainer <- CookieContainer()
        handler.AllowAutoRedirect <- true

        use http = new HttpClient(handler)
        http.DefaultRequestHeaders.Add("Origin", "https://gordianbook.art")
        http.DefaultRequestHeaders.TryAddWithoutValidation("Referer", "https://gordianbook.art/load-json") |> ignore

        printfn "[1/3] Fetching session from https://gordianbook.art/load-json ..."
        use response1 = http.GetAsync("https://gordianbook.art/load-json").GetAwaiter().GetResult()
        response1.EnsureSuccessStatusCode() |> ignore

        printfn "[2/3] Uploading '%s' to https://gordianbook.art/gordian.php ..." inputTwee
        try
            use form = new MultipartFormDataContent()
            form.Add(new StringContent "import-json", "mode")
            form.Add(new StringContent "", "story-json")

            use fileStream = File.OpenRead inputTwee
            use fileContent = new StreamContent(fileStream)
            fileContent.Headers.ContentType <- MediaTypeHeaderValue "application/octet-stream"
            form.Add(fileContent, "story-json-upload", Path.GetFileName inputTwee)

            use response2 = http.PostAsync("https://gordianbook.art/gordian.php", form).GetAwaiter().GetResult()
            if not response2.IsSuccessStatusCode then
                eprintfn "Warning: upload returned HTTP %d (continuing to try download)..." (int response2.StatusCode)
        with ex ->
            eprintfn "Warning: upload failed: %s (continuing to try download)..." ex.Message

        printfn "[3/3] Downloading PDF from https://gordianbook.art/pdf ..."
        use response3 = http.GetAsync("https://gordianbook.art/pdf", HttpCompletionOption.ResponseHeadersRead).GetAwaiter().GetResult()
        response3.EnsureSuccessStatusCode() |> ignore

        use responseStream = response3.Content.ReadAsStreamAsync().GetAwaiter().GetResult()
        use outputStream = File.Create outputPdf
        responseStream.CopyToAsync(outputStream).GetAwaiter().GetResult()

        if File.Exists outputPdf then
            printfn "Done: %s" outputPdf
        else
            eprintfn "Error: output file was not created: %s" outputPdf
            Environment.Exit 1
    with ex ->
        eprintfn "Error: %s" ex.Message
        Environment.Exit(1)
