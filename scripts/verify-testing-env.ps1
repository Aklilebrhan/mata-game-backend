param(
    [string]$BaseUrl = "http://localhost:8080",
    [string]$ServerSecret = "MATA_DEV_UNITY_NETCODE_SERVER_SECRET_CHANGE_ME"
)

$ErrorActionPreference = "Stop"

Write-Host "1. Checking API health endpoints..." -ForegroundColor Cyan
$live = Invoke-RestMethod -Uri "$BaseUrl/health/live" -Method Get
$ready = Invoke-RestMethod -Uri "$BaseUrl/health/ready" -Method Get
Write-Host "   /health/live => $live | /health/ready => $ready"

Write-Host "2. Checking Swagger OpenAPI JSON..." -ForegroundColor Cyan
$swagger = Invoke-RestMethod -Uri "$BaseUrl/swagger/v1/swagger.json" -Method Get
Write-Host "   Swagger title: $($swagger.info.title) (paths: $($swagger.paths.PSObject.Properties.Count))"

Write-Host "3. Registering test student & verifying PostgreSQL persistence..." -ForegroundColor Cyan
$suffix = Get-Random -Minimum 10000 -Maximum 99999
$regBody = @{
    username = "smoke_$suffix"
    email = "smoke_$suffix@example.com"
    password = "CampusLife#2026"
    displayName = "Smoke Student $suffix"
    campusAffiliation = 0
    department = "Computer Science"
} | ConvertTo-Json

$auth = Invoke-RestMethod -Uri "$BaseUrl/api/v1/accounts/register" -Method Post -ContentType "application/json" -Body $regBody
$headers = @{ Authorization = "Bearer $($auth.accessToken)" }
Write-Host "   Registered $($auth.account.username) (PlayerId: $($auth.account.playerId))"

Write-Host "4. Matchmaking & validating Netcode ticket -> populating Redis state..." -ForegroundColor Cyan
$match = Invoke-RestMethod -Uri "$BaseUrl/api/v1/sessions/matchmake" -Method Post -Headers $headers -ContentType "application/json" -Body '{"mode":0,"preferredZoneId":"4kilo-square"}'
$serverHeaders = @{ "X-Server-Secret" = $ServerSecret }
$validateBody = @{
    joinTicket = $match.joinTicket
    sessionId = $match.sessionId
    serverKey = "default-local-ngo"
} | ConvertTo-Json
$validated = Invoke-RestMethod -Uri "$BaseUrl/api/v1/internal/netcode/validate-ticket" -Method Post -Headers $serverHeaders -ContentType "application/json" -Body $validateBody
Write-Host "   Ticket valid: $($validated.isValid) | SpawnZone: $($validated.player.spawnZoneId)"

Write-Host "5. Inspecting PostgreSQL rows & Redis keys via Docker..." -ForegroundColor Cyan
docker exec mata-postgres psql -U mata_admin -d mata_game -c "SELECT count(*) AS accounts FROM accounts; SELECT count(*) AS zones FROM world_zones; SELECT count(*) AS equipped FROM equipped_items;"
docker exec mata-redis redis-cli KEYS "*"

Write-Host "6. Running xUnit test suite..." -ForegroundColor Cyan
dotnet test MataGameBackend.sln

Write-Host "`nAll checks completed! Open:" -ForegroundColor Green
Write-Host "  Swagger UI:    $BaseUrl/swagger"
Write-Host "  Redis Insight: http://localhost:5540"
