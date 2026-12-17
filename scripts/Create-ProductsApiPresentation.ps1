$ErrorActionPreference = 'Stop'
$outputPath = 'D:\Project\CrudApp\ProductsApi-Project-Presentation.pptx'

$ppLayoutTitle = 1
$ppLayoutText = 2
$ppLayoutBlank = 12
$ppAlignCenter = 2

function Add-TitleSlide($pres, $title, $subtitle) {
    $slide = $pres.Slides.Add($pres.Slides.Count + 1, $ppLayoutTitle)
    $slide.Shapes.Title.TextFrame.TextRange.Text = $title
    if ($slide.Shapes.Count -ge 2) {
        $slide.Shapes[2].TextFrame.TextRange.Text = $subtitle
    }
}

function Add-BulletSlide($pres, $title, $bullets) {
    $slide = $pres.Slides.Add($pres.Slides.Count + 1, $ppLayoutText)
    $slide.Shapes.Title.TextFrame.TextRange.Text = $title
    $body = $slide.Shapes[2].TextFrame.TextRange
    $body.Text = ($bullets -join "`r")
    $body.ParagraphFormat.Bullet.Type = 1
}

$ppt = New-Object -ComObject PowerPoint.Application
$ppt.Visible = -1
$pres = $ppt.Presentations.Add()

Add-TitleSlide $pres 'ProductsApi' @"
ASP.NET Core 8 REST API
CrudApp Backend | SQL Server · JWT · Angular-ready
$(Get-Date -Format 'MMMM yyyy')
"@

Add-BulletSlide $pres 'Project Overview' @(
    'Full-featured product management REST API for the CrudApp solution',
    'Backend: .NET 8 Web API with Entity Framework Core',
    'Database: Microsoft SQL Server (Quantum on DESKTOP-2ACV2NE)',
    'Frontend integration: CORS enabled for Angular (localhost:4200)',
    'OpenAPI / Swagger for interactive API documentation'
)

Add-BulletSlide $pres 'Technology Stack' @(
    'Runtime: .NET 8, C#, ASP.NET Core Web API',
    'Data: EF Core 8, SQL Server, code-first migrations',
    'Security: JWT Bearer authentication, BCrypt passwords',
    'Libraries: Serilog, ClosedXML, QuestPDF, MaxMind GeoIP2',
    'Resilience: Built-in rate limiting (global, API, auth policies)'
)

Add-BulletSlide $pres 'Architecture' @(
    'Controllers — HTTP endpoints (Products, Auth, Users, Ip)',
    'Services — JWT, User, Export, GeoIP, Image storage, Client IP',
    'Data — AppDbContext, in-memory seed, automatic migrations on startup',
    'Middleware — Exception logging, Serilog request logging, forwarded headers',
    'Configuration — appsettings.json (Jwt, Auth, GeoIp, FileStorage, RateLimiting)'
)

Add-BulletSlide $pres 'Authentication & Users' @(
    'POST /api/auth/register — create account (username, email, password)',
    'POST /api/auth/login — returns JWT token',
    'Users table with unique username/email, BCrypt password hashes',
    'GET /api/users, /api/users/{id}, /api/users/me — JWT required',
    'Default admin seeded from config on first run (admin / admin123)'
)

Add-BulletSlide $pres 'Products CRUD' @(
    'GET /api/products — list all products',
    'GET /api/products/{id} — get by id',
    'POST /api/products — create',
    'PUT /api/products/{id} — update',
    'DELETE /api/products/{id} — delete (removes image file if present)',
    'Products table: Id, Name, Description, Price, ImageUrl'
)

Add-BulletSlide $pres 'Export & File Upload' @(
    'GET /api/products/export/excel — download products as .xlsx (ClosedXML)',
    'GET /api/products/export/pdf — download products as .pdf (QuestPDF)',
    'POST /api/products/{id}/image — multipart upload (max 5 MB, jpg/png/webp/gif)',
    'DELETE /api/products/{id}/image — remove product image',
    'Static files served at /uploads/products/{filename}'
)

Add-BulletSlide $pres 'IP & Geo Location' @(
    'GET /api/ip — caller public IP + optional GeoLite2 location',
    'GET /api/ip/{address} — geo lookup for a specific IP',
    'MaxMind GeoLite2 database path configured in appsettings (GeoIp section)',
    'Client IP from X-Forwarded-For, X-Real-IP, or connection remote address'
)

Add-BulletSlide $pres 'Security & Operations' @(
    'All product/user endpoints require Authorization: Bearer {token}',
    'Anonymous: login, register, /api/ip',
    'Rate limiting: 429 Too Many Requests with JSON message',
    'Serilog: logs/app-*.log and logs/errors-*.log (daily rolling)',
    'Global exception middleware returns safe JSON on unhandled errors'
)

Add-BulletSlide $pres 'Database Schema' @(
    'Products — product catalog with optional ImageUrl',
    'Users — registered accounts and seeded admin',
    'EF Core migrations: InitialCreate, AddUsersTable, AddProductImageUrl',
    'Connection string in appsettings: ConnectionStrings:DefaultConnection'
)

Add-BulletSlide $pres 'How to Run' @(
    '1. Ensure SQL Server is running and database Quantum exists',
    '2. Place GeoLite2-City.mmdb in GeoData/ (optional, for geo features)',
    '3. Open solution in Visual Studio 2022 — F5 (http://localhost:5058)',
    '4. Swagger UI: /swagger — authorize with token from POST /api/auth/login',
    '5. ProductsApi.http file includes sample requests for REST Client'
)

Add-BulletSlide $pres 'Future Enhancements' @(
    'Role-based authorization (Admin vs Viewer)',
    'Pagination, search, and filtering on products',
    'Refresh tokens and password reset',
    'Health checks and Docker deployment',
    'Categories, stock quantity, and audit fields on entities'
)

Add-TitleSlide $pres 'Thank You' 'ProductsApi — Built with ASP.NET Core 8 | Questions?'

if (Test-Path $outputPath) { Remove-Item $outputPath -Force }
$pres.SaveAs($outputPath)
$pres.Close()
$ppt.Quit()
[System.Runtime.Interopservices.Marshal]::ReleaseComObject($ppt) | Out-Null

Write-Host "Created: $outputPath"
