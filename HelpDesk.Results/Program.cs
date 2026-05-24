using System.Text;
using HelpDesk.Results.Results;
using HelpDesk.Results.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSwaggerGen();
builder.Services.AddOpenApi();
builder.Services.AddSingleton<ITicketRepository, InMemoryTicketRepository>();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
    
    app.UseDeveloperExceptionPage();
    app.MapOpenApi();
}
else
{
    app.UseExceptionHandler("/error/exception");
}

app.UseStatusCodePagesWithReExecute("/error/status/{0}");

app.MapGet("/", () => Results.Extensions.Html("""
    <!doctype html>
    <html lang="ru">
    <head>
        <meta charset="utf-8">
        <meta name="viewport" content="width=device-width, initial-scale=1">
        <title>HelpDesk.Results</title>
        <style>
            body { max-width: 920px; margin: 40px auto; line-height: 1.5; color: #1f2937; }
            h1 { color: #0f4c81; }
            a { color: #0f4c81; }
            li { margin: 6px 0; }
            code { background: #eef2f7; padding: 2px 5px; border-radius: 4px; }
        </style>
    </head>
    <body>
        <h1>HelpDesk.Results</h1>
        <p>Учебный сервис заявок службы поддержки для проверки обработки ошибок, HTTP-статусов и Results API.</p>
        <h2>Маршруты для проверки</h2>
        <ul>
            <li><a href="/about/text">/about/text</a> и <a href="/about/content">/about/content</a></li>
            <li><a href="/api/tickets">/api/tickets</a>, <a href="/api/tickets/1">/api/tickets/1</a>, <a href="/api/tickets/999">/api/tickets/999</a></li>
            <li><a href="/api/tickets/create?title=Printer&priority=2">/api/tickets/create?title=Printer&amp;priority=2</a></li>
            <li><a href="/api/tickets/create?priority=2">/api/tickets/create?priority=2</a></li>
            <li><a href="/status/unauthorized">/status/unauthorized</a>, <a href="/status/forbidden">/status/forbidden</a>, <a href="/status/custom/418">/status/custom/418</a></li>
            <li><a href="/redirect/old-tickets">/redirect/old-tickets</a> и <a href="/redirect/ticket/1">/redirect/ticket/1</a></li>
            <li><a href="/files/readme">/files/readme</a>, <a href="/throw">/throw</a>, <a href="/unknown">/unknown</a></li>
        </ul>
    </body>
    </html>
    """));

app.MapGet("/about/text", () =>
    Results.Text("HelpDesk.Results возвращает простой текст через Results.Text()"));

app.MapGet("/about/content", () =>
    Results.Content(
        "HelpDesk.Results возвращает текст через Results.Content() с явно заданным MIME-типом и кодировкой",
        "text/plain; charset=utf-8",
        Encoding.UTF8));

app.MapGet("/api/tickets", (ITicketRepository repository) =>
    Results.Json(repository.GetAll()));

app.MapGet("/api/tickets/{id:int}", (int id, ITicketRepository repository) =>
{
    var ticket = repository.GetById(id);

    return ticket is null
        ? Results.NotFound(new { message = $"Ticket {id} not found" })
        : Results.Ok(ticket);
}).WithName("ticket-detail");

app.MapGet("/api/tickets/create", (string? title, int priority, ITicketRepository repository) =>
{
    if (string.IsNullOrWhiteSpace(title))
    {
        return Results.BadRequest(new { message = "Title is required" });
    }

    if (priority < 1)
    {
        return Results.BadRequest(new { message = "Priority must be greater than zero" });
    }

    var ticket = repository.Create(title, priority);

    return Results.Created($"/api/tickets/{ticket.Id}", ticket);
});

app.MapGet("/status/unauthorized", () =>
    Results.Unauthorized());

app.MapGet("/status/forbidden", () =>
    Results.StatusCode(StatusCodes.Status403Forbidden));

app.MapGet("/status/custom/418", () =>
    Results.StatusCode(StatusCodes.Status418ImATeapot));

app.MapGet("/redirect/old-tickets", () =>
    Results.LocalRedirect("/api/tickets"));

app.MapGet("/redirect/ticket/{id:int}", (int id) =>
    Results.RedirectToRoute("ticket-detail", new { id }));

app.MapGet("/files/readme", (IWebHostEnvironment environment) =>
{
    var webRoot = environment.WebRootPath ?? Path.Combine(environment.ContentRootPath, "wwwroot");
    var filePath = Path.Combine(webRoot, "files", "readme.txt");

    return Results.File(filePath, "text/plain; charset=utf-8", "readme.txt");
});

app.MapGet("/throw", () =>
{
    throw new InvalidOperationException("Test exception from /throw");
});

app.MapGet("/error/exception", () =>
    Results.Problem(
        title: "Server error",
        detail: "Request failed while processing",
        statusCode: StatusCodes.Status500InternalServerError));

app.MapGet("/error/status/{code:int}", (int code) =>
{
    var message = code switch
    {
        StatusCodes.Status400BadRequest => "Bad request",
        StatusCodes.Status401Unauthorized => "Authentication is required",
        StatusCodes.Status403Forbidden => "Access is forbidden",
        StatusCodes.Status404NotFound => "Requested resource was not found",
        StatusCodes.Status418ImATeapot => "Custom status 418",
        _ => $"HTTP error {code}"
    };

    return Results.Json(new { status = code, message }, statusCode: code);
});

app.Run();
