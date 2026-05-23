// ============================================================
//  AutoTube.API — Controllers/ScriptController.cs
//  Exposes the POST /api/script endpoint consumed by the
//  Vanilla JS frontend (Supports both Shorts and Long Videos).
// ============================================================

using System;
using System.Net.Http;
using System.Threading.Tasks;
using AutoTube.API.Models;
using AutoTube.API.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;

namespace AutoTube.API.Controllers
{
    /// <summary>
    /// Handles all script-generation requests for the AutoTube dashboard.
    /// </summary>
    [ApiController]
    [Route("api/[controller]")]          // → /api/script
    [Produces("application/json")]
    public class ScriptController : ControllerBase
    {
        private readonly IGeminiService _gemini;
        private readonly ILogger<ScriptController> _logger;

        public ScriptController(
            IGeminiService gemini,
            ILogger<ScriptController> logger)
        {
            _gemini = gemini;
            _logger = logger;
        }

        // ── POST /api/script ──────────────────────────────────

        /// <summary>
        /// Accepts a topic, tone, length, and videoType, then returns a fully generated
        /// YouTube script tailored to the requested blueprint layout.
        /// </summary>
        /// <param name="request">The script configuration from the frontend.</param>
        /// <returns>
        /// 200 OK  — object (ScriptResponse or YouTubeLongResponse depending on VideoType)
        /// 400 Bad Request — if the topic is missing.
        /// 504 Gateway Timeout — if Gemini takes too long.
        /// 502 Bad Gateway — for any other upstream failure.
        /// </returns>
        [HttpPost]
        [ProducesResponseType(typeof(object), StatusCodes.Status200OK)] 
        [ProducesResponseType(typeof(ErrorResponse),  StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ErrorResponse),  StatusCodes.Status504GatewayTimeout)]
        [ProducesResponseType(typeof(ErrorResponse),  StatusCodes.Status502BadGateway)]
        public async Task<IActionResult> GenerateScript([FromBody] ScriptRequest request)
        {
            // ── Input validation ──────────────────────────────
            if (string.IsNullOrWhiteSpace(request?.Topic))
            {
                return BadRequest(new ErrorResponse
                {
                    Message = "Topic is required and cannot be empty.",
                    Code    = "MISSING_TOPIC"
                });
            }

            string currentVideoType = request.VideoType?.ToLower() ?? "shorts";

            _logger.LogInformation(
                "Generating script — Topic: {Topic} | Tone: {Tone} | Length: {Length} | Type: {VideoType}",
                request.Topic, request.Tone, request.Length, currentVideoType);

            try
            {
                // ── Delegate to the Gemini service (Returns object) ────────────
                var script = await _gemini.GenerateScriptAsync(request);

                // استخراج الـ Stats بأمان بناءً على نوع الـ Response الراجع
                int totalWords = 0;
                string duration = "0s";

                if (script is ScriptResponse shortsResponse)
                {
                    totalWords = shortsResponse.Stats?.TotalWords ?? 0;
                    duration = shortsResponse.Stats?.Duration ?? "0s";
                }
                else if (script is YouTubeLongResponse longResponse)
                {
                    totalWords = longResponse.Stats?.TotalWords ?? 0;
                    duration = longResponse.Stats?.Duration ?? "0s";
                }

                _logger.LogInformation(
                    "Script generated successfully — {Words} words, duration {Duration}",
                    totalWords, duration);

                return Ok(script);
            }
            catch (TimeoutException ex)
            {
                _logger.LogWarning(ex, "Gemini request timed out.");
                return StatusCode(StatusCodes.Status504GatewayTimeout, new ErrorResponse
                {
                    Message = "The AI service took too long to respond. Please try again.",
                    Code    = "GEMINI_TIMEOUT"
                });
            }
            catch (HttpRequestException ex)
            {
                _logger.LogError(ex, "HTTP error communicating with Gemini.");
                return StatusCode(StatusCodes.Status502BadGateway, new ErrorResponse
                {
                    Message = "Could not reach the AI service. Check your API key or try later.",
                    Code    = "GEMINI_HTTP_ERROR"
                });
            }
            catch (InvalidOperationException ex)
            {
                _logger.LogError(ex, "Gemini returned an unexpected response format.");
                return StatusCode(StatusCodes.Status502BadGateway, new ErrorResponse
                {
                    Message = "The AI service returned an unreadable response. Please retry.",
                    Code    = "GEMINI_PARSE_ERROR"
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error during script generation.");
                return StatusCode(StatusCodes.Status500InternalServerError, new ErrorResponse
                {
                    Message = "An unexpected server error occurred.",
                    Code    = "INTERNAL_ERROR"
                });
            }
        }

        // ── GET /api/script/health ────────────────────────────

        /// <summary>
        /// Simple liveness check so the frontend can verify the API is up.
        /// </summary>
        [HttpGet("health")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        public IActionResult Health() =>
            Ok(new { status = "healthy", timestamp = DateTime.UtcNow });
    }

    // ── Error DTO ─────────────────────────────────────────────

    /// <summary>
    /// Uniform error envelope returned for all non-200 responses.
    /// </summary>
    public class ErrorResponse
    {
        public string Message { get; set; } = string.Empty;
        public string Code    { get; set; } = string.Empty;
    }
}