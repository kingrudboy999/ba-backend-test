package api

import "html/template"

// html/template escapes the name, so any project name is safe on the page.
var homePage = template.Must(template.New("home").Parse(`<!doctype html>
<html lang="en">
<head><meta charset="utf-8"><meta name="viewport" content="width=device-width, initial-scale=1"><title>{{.}}</title></head>
<body style="font-family: system-ui, sans-serif; max-width: 40rem; margin: 3rem auto; padding: 0 1rem; line-height: 1.5">
<h1>{{.}}</h1>
<p>A Go API. Routes:</p>
<ul>
<li><code>GET /api/health</code></li>
<li><code>GET /api/items</code>, <code>POST /api/items</code> with <code>{"name": "…"}</code></li>
<li><code>DELETE /api/items/{id}</code></li>
</ul>
</body>
</html>
`))
