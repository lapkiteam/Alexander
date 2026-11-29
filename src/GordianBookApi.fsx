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
    let create () =
        let handler = new HttpClientHandler()
        handler.CookieContainer <- CookieContainer()
        handler.AllowAutoRedirect <- true

        let http = new HttpClient(handler)
        http.DefaultRequestHeaders.Add(
            "Origin",
            "https://gordianbook.art"
        )
        http.DefaultRequestHeaders.TryAddWithoutValidation(
            "Referer",
            "https://gordianbook.art/load-json"
        ) |> ignore
        http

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
        use http = create ()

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
