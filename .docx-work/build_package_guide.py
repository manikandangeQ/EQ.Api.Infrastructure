from docx import Document
from docx.enum.section import WD_SECTION
from docx.enum.table import WD_CELL_VERTICAL_ALIGNMENT, WD_TABLE_ALIGNMENT
from docx.enum.text import WD_ALIGN_PARAGRAPH, WD_BREAK, WD_LINE_SPACING
from docx.oxml import OxmlElement
from docx.oxml.ns import qn
from docx.shared import Inches, Pt, RGBColor


OUTPUT = r"D:\eQResponseWrapper\docs\eQ.ApiInfrastructure.ProjectGuide.docx"


def set_cell_shading(cell, fill):
    tc_pr = cell._tc.get_or_add_tcPr()
    shd = tc_pr.find(qn("w:shd"))
    if shd is None:
        shd = OxmlElement("w:shd")
        tc_pr.append(shd)
    shd.set(qn("w:fill"), fill)


def set_cell_margins(cell, top=100, start=120, bottom=100, end=120):
    tc = cell._tc
    tc_pr = tc.get_or_add_tcPr()
    tc_mar = tc_pr.first_child_found_in("w:tcMar")
    if tc_mar is None:
        tc_mar = OxmlElement("w:tcMar")
        tc_pr.append(tc_mar)
    for margin, value in (("top", top), ("start", start), ("bottom", bottom), ("end", end)):
        node = tc_mar.find(qn(f"w:{margin}"))
        if node is None:
            node = OxmlElement(f"w:{margin}")
            tc_mar.append(node)
        node.set(qn("w:w"), str(value))
        node.set(qn("w:type"), "dxa")


def set_table_borders(table, color="D9D9D9", size="6"):
    tbl_pr = table._tbl.tblPr
    borders = tbl_pr.find(qn("w:tblBorders"))
    if borders is None:
        borders = OxmlElement("w:tblBorders")
        tbl_pr.append(borders)
    for edge in ("top", "left", "bottom", "right", "insideH", "insideV"):
        tag = f"w:{edge}"
        element = borders.find(qn(tag))
        if element is None:
            element = OxmlElement(tag)
            borders.append(element)
        element.set(qn("w:val"), "single")
        element.set(qn("w:sz"), size)
        element.set(qn("w:color"), color)


def set_repeat_table_header(row):
    tr_pr = row._tr.get_or_add_trPr()
    tbl_header = OxmlElement("w:tblHeader")
    tbl_header.set(qn("w:val"), "true")
    tr_pr.append(tbl_header)


def add_page_number(paragraph):
    paragraph.alignment = WD_ALIGN_PARAGRAPH.RIGHT
    run = paragraph.add_run("Page ")
    run.font.name = "Aptos"
    run.font.size = Pt(9)
    run.font.color.rgb = RGBColor(89, 89, 89)
    fld_char_begin = OxmlElement("w:fldChar")
    fld_char_begin.set(qn("w:fldCharType"), "begin")
    instr_text = OxmlElement("w:instrText")
    instr_text.set(qn("xml:space"), "preserve")
    instr_text.text = " PAGE "
    fld_char_end = OxmlElement("w:fldChar")
    fld_char_end.set(qn("w:fldCharType"), "end")
    run._r.append(fld_char_begin)
    run._r.append(instr_text)
    run._r.append(fld_char_end)


def set_keep_with_next(paragraph, enabled=True):
    paragraph.paragraph_format.keep_with_next = enabled


def add_body(doc, text, bold_lead=None):
    paragraph = doc.add_paragraph(style="Body Text")
    if bold_lead and text.startswith(bold_lead):
        lead = paragraph.add_run(bold_lead)
        lead.bold = True
        paragraph.add_run(text[len(bold_lead):])
    else:
        paragraph.add_run(text)
    return paragraph


def add_bullets(doc, items):
    for item in items:
        paragraph = doc.add_paragraph(style="List Bullet")
        paragraph.add_run(item)


def add_code(doc, code):
    paragraph = doc.add_paragraph(style="Code Block")
    paragraph.paragraph_format.keep_together = True
    paragraph.paragraph_format.keep_with_next = False
    run = paragraph.add_run(code.strip())
    return paragraph


def add_section_heading(doc, title):
    doc.add_page_break()
    heading = doc.add_paragraph(style="Heading 1")
    heading.add_run(title)
    return heading


doc = Document()
section = doc.sections[0]
section.page_width = Inches(8.5)
section.page_height = Inches(11)
section.top_margin = Inches(0.72)
section.bottom_margin = Inches(0.68)
section.left_margin = Inches(0.82)
section.right_margin = Inches(0.82)

styles = doc.styles
normal = styles["Normal"]
normal.font.name = "Aptos"
normal.font.size = Pt(10.5)
normal.font.color.rgb = RGBColor(31, 31, 31)
normal.paragraph_format.space_after = Pt(6)
normal.paragraph_format.line_spacing = 1.08

body = styles["Body Text"]
body.font.name = "Aptos"
body.font.size = Pt(10.5)
body.font.color.rgb = RGBColor(31, 31, 31)
body.paragraph_format.space_after = Pt(7)
body.paragraph_format.line_spacing = 1.08

title_style = styles["Title"]
title_style.font.name = "Aptos Display"
title_style.font.size = Pt(28)
title_style.font.bold = True
title_style.font.color.rgb = RGBColor(0, 0, 0)
title_style.paragraph_format.space_after = Pt(10)
title_style_ppr = title_style._element.get_or_add_pPr()
title_style_border = title_style_ppr.find(qn("w:pBdr"))
if title_style_border is not None:
    title_style_ppr.remove(title_style_border)

for style_name, size, before, after in (("Heading 1", 18, 0, 10), ("Heading 2", 13, 10, 5)):
    style = styles[style_name]
    style.font.name = "Aptos Display"
    style.font.size = Pt(size)
    style.font.bold = True
    style.font.color.rgb = RGBColor(0, 0, 0)
    style.paragraph_format.space_before = Pt(before)
    style.paragraph_format.space_after = Pt(after)
    style.paragraph_format.keep_with_next = True

list_bullet = styles["List Bullet"]
list_bullet.font.name = "Aptos"
list_bullet.font.size = Pt(10.25)
list_bullet.paragraph_format.left_indent = Inches(0.25)
list_bullet.paragraph_format.first_line_indent = Inches(-0.15)
list_bullet.paragraph_format.space_after = Pt(3)

code_style = styles.add_style("Code Block", 1)
code_style.font.name = "Consolas"
code_style.font.size = Pt(8.4)
code_style.font.color.rgb = RGBColor(31, 31, 31)
code_style.paragraph_format.left_indent = Inches(0.18)
code_style.paragraph_format.right_indent = Inches(0.18)
code_style.paragraph_format.space_before = Pt(4)
code_style.paragraph_format.space_after = Pt(8)
code_style.paragraph_format.line_spacing = 1.0
code_style._element.get_or_add_pPr().append(OxmlElement("w:shd"))
code_style._element.pPr[-1].set(qn("w:fill"), "F3F5F7")

footer = section.footer
footer.paragraphs[0].clear()
add_page_number(footer.paragraphs[0])

title = doc.add_paragraph(style="Title")
title.add_run("eQ API Infrastructure Project Guide")
title_ppr = title._p.get_or_add_pPr()
title_border = title_ppr.find(qn("w:pBdr"))
if title_border is not None:
    title_ppr.remove(title_border)
subtitle = doc.add_paragraph()
subtitle_run = subtitle.add_run("Purpose configuration and practical examples for .NET 10 services")
subtitle_run.font.name = "Aptos"
subtitle_run.font.size = Pt(13)
subtitle_run.font.color.rgb = RGBColor(89, 89, 89)
subtitle.paragraph_format.space_after = Pt(14)

add_body(
    doc,
    "This guide explains the four ASP.NET-facing projects in the eQ.ApiInfrastructure package family. "
    "Each project adds one focused capability on top of the shared response and Result types, so a service can install only what it needs. "
    "All examples assume a controller-based .NET 10 API using Microsoft dependency injection.",
)

overview_heading = doc.add_paragraph(style="Heading 1")
overview_heading.add_run("Project overview")

table = doc.add_table(rows=1, cols=3)
table.alignment = WD_TABLE_ALIGNMENT.CENTER
table.autofit = False
table.columns[0].width = Inches(2.05)
table.columns[1].width = Inches(2.35)
table.columns[2].width = Inches(2.35)
set_table_borders(table)
headers = ["Project", "Primary responsibility", "Typical use"]
for index, text in enumerate(headers):
    cell = table.rows[0].cells[index]
    cell.width = table.columns[index].width
    set_cell_shading(cell, "1F4E78")
    set_cell_margins(cell)
    cell.vertical_alignment = WD_CELL_VERTICAL_ALIGNMENT.CENTER
    paragraph = cell.paragraphs[0]
    paragraph.alignment = WD_ALIGN_PARAGRAPH.LEFT
    run = paragraph.add_run(text)
    run.bold = True
    run.font.name = "Aptos"
    run.font.size = Pt(9.5)
    run.font.color.rgb = RGBColor(255, 255, 255)
set_repeat_table_header(table.rows[0])

rows = [
    ("eQ.ApiInfrastructure.\nAspNetCore", "Connects the shared envelope and Result types to ASP.NET Core MVC.", "Standard responses, action results, trace metadata, Problem Details, optional 401 and 403 envelopes."),
    ("eQ.ApiInfrastructure.\nValidation", "Runs FluentValidation automatically before controller actions.", "Request validation, configurable 422 responses, async rules, and endpoint opt-out."),
    ("eQ.ApiInfrastructure.\nIdempotency", "Prevents duplicate execution of keyed POST requests.", "Safe client retries, exact response replay, concurrency control, and pluggable storage."),
    ("eQ.ApiInfrastructure.\nResilience", "Adds Polly v8 resilience pipelines to typed HttpClient registrations.", "Retry, circuit breaker, attempt and overall timeouts, and optional concurrency limits."),
]
for row_index, row_values in enumerate(rows, start=1):
    cells = table.add_row().cells
    fill = "EAF2F8" if row_index % 2 == 0 else "FFFFFF"
    for index, text in enumerate(row_values):
        cell = cells[index]
        cell.width = table.columns[index].width
        set_cell_shading(cell, fill)
        set_cell_margins(cell)
        cell.vertical_alignment = WD_CELL_VERTICAL_ALIGNMENT.CENTER
        paragraph = cell.paragraphs[0]
        paragraph.paragraph_format.space_after = Pt(0)
        run = paragraph.add_run(text)
        run.font.name = "Aptos"
        run.font.size = Pt(9.2)
        if index == 0:
            run.bold = True

add_body(
    doc,
    "Shared registration pattern. Each satellite package extends the ApiInfrastructureBuilder returned by AddApiInfrastructure. "
    "This keeps configuration strongly typed while preserving separate NuGet dependencies.",
    bold_lead="Shared registration pattern.",
)

add_section_heading(doc, "eQ ApiInfrastructure AspNetCore")
add_body(
    doc,
    "This project is the ASP.NET Core boundary for the package family. It registers MVC filters and JSON settings, converts ApiResponse and Result values into IActionResult objects, enriches outgoing envelopes with request metadata, and optionally formats authorization failures.",
)

h = doc.add_paragraph(style="Heading 2"); h.add_run("What it provides")
add_bullets(doc, [
    "AddApiInfrastructure as the common service-registration entry point.",
    "ToActionResult extensions for ApiResponse, ApiResponse<T>, and Result<T>.",
    "Automatic trace ID, correlation ID, and UTC timestamp enrichment.",
    "Envelope or RFC 7807 Problem Details output selected through ApiInfrastructureOptions.",
    "An optional authorization result handler for standardized 401 and 403 response bodies.",
])

h = doc.add_paragraph(style="Heading 2"); h.add_run("Basic configuration")
add_code(doc, '''using eQ.ApiInfrastructure.AspNetCore;

builder.Services.AddControllers();
builder.Services
    .AddApiInfrastructure(options =>
        options.ResponseFormat = ApiResponseFormat.Envelope)
    .AddApiInfrastructureAuthenticationEnvelope();''')

add_body(
    doc,
    "The authentication helper is optional. Without it, .NET 10 keeps its normal API behavior and may return an empty 401 or 403 body.",
)

h = doc.add_paragraph(style="Heading 2"); h.add_run("Controller example")
add_code(doc, '''using eQ.ApiInfrastructure;
using eQ.ApiInfrastructure.AspNetCore;
using Microsoft.AspNetCore.Mvc;

[HttpPost]
public async Task<IActionResult> Create(
    CreateOrderRequest request,
    CancellationToken cancellationToken)
{
    Result<Order> result =
        await orderService.CreateAsync(request, cancellationToken);

    return result.ToActionResult(StatusCodes.Status201Created);
}''')

add_body(
    doc,
    "Successful results use the requested success status. Failed results are mapped from their stable error code; built-in mappings include validation_failed, unauthorized, forbidden, not_found, conflict, and too_many_requests. Unknown error codes default to 500 unless a custom IErrorStatusCodeMapper is supplied.",
)

add_section_heading(doc, "eQ ApiInfrastructure Validation")
add_body(
    doc,
    "This project integrates FluentValidation with MVC through an asynchronous action filter. It discovers validators from an assembly, validates incoming action arguments, and stops the request before the controller action when validation fails.",
)

h = doc.add_paragraph(style="Heading 2"); h.add_run("What it provides")
add_bullets(doc, [
    "Assembly scanning for IValidator<T> implementations.",
    "Support for synchronous and asynchronous FluentValidation rules.",
    "A standard ApiResponse error body with one ApiError per failure and the property path in Field.",
    "A configurable failure status, defaulting to 422 Unprocessable Entity.",
    "SkipValidationAttribute for actions or controllers that must bypass automatic validation.",
    "Suppression of the built-in ApiController model-state response so validation errors do not bypass the selected contract.",
])

h = doc.add_paragraph(style="Heading 2"); h.add_run("Registration and validator example")
add_code(doc, '''using eQ.ApiInfrastructure.AspNetCore;
using eQ.ApiInfrastructure.Validation;

builder.Services
    .AddApiInfrastructure()
    .AddValidatorsFromAssemblyContaining<Program>(options =>
        options.FailureStatusCode = StatusCodes.Status422UnprocessableEntity);''')

add_code(doc, '''using FluentValidation;

public sealed class CreateOrderValidator
    : AbstractValidator<CreateOrderRequest>
{
    public CreateOrderValidator()
    {
        RuleFor(x => x.CustomerId).NotEmpty();
        RuleFor(x => x.Quantity).GreaterThan(0);
        RuleFor(x => x.Reference)
            .MustAsync(ReferenceIsAvailableAsync)
            .WithMessage("Reference is already in use.");
    }
}''')

add_body(
    doc,
    "When validation fails, the filter does not invoke the controller action. The response contains success false, statusCode 422, and an errors collection. Apply SkipValidation to an exceptional endpoint only when the endpoint performs its own equivalent validation.",
)

add_section_heading(doc, "eQ ApiInfrastructure Idempotency")
add_body(
    doc,
    "This project protects unsafe operations from duplicate execution when a client retries the same request. The middleware fingerprints a keyed request, records the completed response, and replays that response without invoking the endpoint again.",
)

h = doc.add_paragraph(style="Heading 2"); h.add_run("What it provides")
add_bullets(doc, [
    "POST handling by default, with opt-in PUT and PATCH support.",
    "Idempotency-Key header support with an optional RequireKey rule.",
    "A request fingerprint based on method, path and query, body hash, and key.",
    "Exact replay of the stored status, selected headers, content type, and response bytes.",
    "409 idempotency_key_reuse for the same key with a different request.",
    "409 idempotency_in_progress, or bounded waiting, when the first request is still executing.",
    "IDistributedCache storage by default and IIdempotencyStore as the replacement seam.",
])

h = doc.add_paragraph(style="Heading 2"); h.add_run("Service and middleware configuration")
add_code(doc, '''using eQ.ApiInfrastructure.AspNetCore;
using eQ.ApiInfrastructure.Idempotency;

builder.Services.AddDistributedMemoryCache();
builder.Services
    .AddApiInfrastructure()
    .AddApiInfrastructureIdempotency(options =>
    {
        options.RequireKey = false;
        options.TimeToLive = TimeSpan.FromHours(24);
        options.MaxBodySizeBytes = 64 * 1024;
    });

var app = builder.Build();
app.UseApiInfrastructureIdempotency();
app.MapControllers();''')

h = doc.add_paragraph(style="Heading 2"); h.add_run("Client retry example")
add_code(doc, '''using var request = new HttpRequestMessage(
    HttpMethod.Post,
    "/api/orders");

request.Headers.Add("Idempotency-Key", operationId);
request.Content = JsonContent.Create(createOrderRequest);

HttpResponseMessage response = await client.SendAsync(
    request,
    cancellationToken);''')

add_body(
    doc,
    "The same key must represent the same request. Responses with status 200 through 499 are cached by default; 5xx responses and exceptions release the acquisition so a later retry may execute again. Multipart requests and bodies larger than the configured limit are skipped with a structured warning.",
)
add_body(
    doc,
    "Production storage. AddDistributedMemoryCache is suitable for local development and single-instance testing. The supplied distributed-cache store guarantees concurrent exclusion only inside one process because IDistributedCache has no atomic compare-and-set operation. Multi-instance services that require strict exclusion should provide an atomic distributed IIdempotencyStore, commonly backed by Redis or a database transaction.",
    bold_lead="Production storage.",
)

add_section_heading(doc, "eQ ApiInfrastructure Resilience")
add_body(
    doc,
    "This project adds a Polly v8 resilience pipeline to typed HttpClient registrations. It handles transient outbound failures without replacing IHttpClientFactory or introducing a custom client abstraction.",
)

h = doc.add_paragraph(style="Heading 2"); h.add_run("What it provides")
add_bullets(doc, [
    "Exponential retry with jitter for HttpRequestException, 408, 429, and 5xx responses.",
    "Retry-After support for 429 responses.",
    "A circuit breaker that opens after the configured failure threshold and sampling window.",
    "Separate per-attempt and overall timeouts.",
    "An optional concurrency limiter, disabled by default.",
    "Named options validation and Polly built-in telemetry through System.Diagnostics.Metrics.",
])

h = doc.add_paragraph(style="Heading 2"); h.add_run("Typed client registration")
add_code(doc, '''using eQ.ApiInfrastructure.AspNetCore;
using eQ.ApiInfrastructure.Resilience;

builder.Services
    .AddApiInfrastructure()
    .AddResilientHttpClient<CatalogClient>(
        new Uri(builder.Configuration["Catalog:BaseUrl"]!),
        options =>
        {
            options.RetryAttempts = 3;
            options.AttemptTimeout = TimeSpan.FromSeconds(10);
            options.OverallTimeout = TimeSpan.FromSeconds(30);
        });''')

h = doc.add_paragraph(style="Heading 2"); h.add_run("Typed client example")
add_code(doc, '''public sealed class CatalogClient(HttpClient httpClient)
{
    public async Task<Product?> GetProductAsync(
        Guid id,
        CancellationToken cancellationToken)
    {
        return await httpClient.GetFromJsonAsync<Product>(
            $"products/{id}",
            cancellationToken);
    }
}''')

add_body(
    doc,
    "The pipeline applies the overall timeout around the entire operation, followed by the optional concurrency limiter, circuit breaker, retry strategy, and per-attempt timeout. The default circuit settings require five failures in a 30-second sampling window and keep the circuit open for 30 seconds.",
)
add_body(
    doc,
    "Use the overload without a base address when the typed client configures requests itself. Use the primary-handler overload when the service must customize SocketsHttpHandler settings, certificates, proxies, or connection lifetimes.",
)

add_section_heading(doc, "Recommended combination")
add_body(
    doc,
    "A typical command-oriented API uses AspNetCore as the common boundary, Validation for incoming DTOs, Idempotency for retryable create operations, and Resilience for outbound service calls. Each capability remains optional and is enabled through its own registration method.",
)
add_code(doc, '''builder.Services.AddDistributedMemoryCache();

var apiInfrastructure = builder.Services
    .AddApiInfrastructure()
    .AddValidatorsFromAssemblyContaining<Program>()
    .AddApiInfrastructureIdempotency();

apiInfrastructure.AddResilientHttpClient<CatalogClient>(
    catalogBaseAddress);

var app = builder.Build();
app.UseApiInfrastructureIdempotency();
app.MapControllers();''')

add_body(
    doc,
    "Keep the middleware after correlation and exception handling, but before endpoint execution. Install only the satellite packages that the service uses so FluentValidation and Polly do not become unnecessary transitive dependencies.",
)

core_props = doc.core_properties
core_props.title = "eQ API Infrastructure Project Guide"
core_props.subject = "Brief guide to eQ.ApiInfrastructure ASP.NET Core satellite packages"
core_props.author = "eQ"
core_props.keywords = "eQ, .NET 10, ASP.NET Core, validation, idempotency, resilience"

doc.save(OUTPUT)
print(OUTPUT)
