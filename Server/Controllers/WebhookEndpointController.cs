using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using System.Collections.Generic;
using Microsoft.AspNetCore.Http;
using Oqtane.Shared;
using Oqtane.Enums;
using Oqtane.Infrastructure;
using StudioElf.Module.WebhookHub.Services;
using Oqtane.Controllers;
using System.Net;
using System.Threading.Tasks;

namespace StudioElf.Module.WebhookHub.Controllers
{
    [Route(ControllerRoutes.ApiRoute)]
    public class WebhookEndpointController : ModuleControllerBase
    {
        private readonly IWebhookEndpointService _endpointService;

        public WebhookEndpointController(
            IWebhookEndpointService endpointService,
            ILogManager logger,
            IHttpContextAccessor accessor) : base(logger, accessor)
        {
            _endpointService = endpointService;
        }

        // GET: api/<controller>?moduleid=x
        [HttpGet]
        [Authorize]
        public async Task<IEnumerable<Models.WebhookEndpoint>> Get(string moduleid)
        {
            if (int.TryParse(moduleid, out var moduleId) && IsAuthorizedEntityId(EntityNames.Module, moduleId))
            {
                return await _endpointService.GetEndpointsAsync(moduleId);
            }

            _logger.Log(LogLevel.Error, this, LogFunction.Security, "Unauthorized Webhook Endpoint Get Attempt {ModuleId}", moduleid);
            HttpContext.Response.StatusCode = (int)HttpStatusCode.Forbidden;
            return null;
        }

        // GET api/<controller>/5/6
        [HttpGet("{id}/{moduleid}")]
        [Authorize]
        public async Task<Models.WebhookEndpoint> Get(int id, int moduleid)
        {
            if (!IsAuthorizedEntityId(EntityNames.Module, moduleid))
            {
                _logger.Log(LogLevel.Error, this, LogFunction.Security, "Unauthorized Webhook Endpoint Get Attempt {WebhookEndpointId} {ModuleId}", id, moduleid);
                HttpContext.Response.StatusCode = (int)HttpStatusCode.Forbidden;
                return null;
            }

            var endpoint = await _endpointService.GetEndpointAsync(id, moduleid);
            if (endpoint == null)
            {
                HttpContext.Response.StatusCode = (int)HttpStatusCode.NotFound;
            }

            return endpoint;
        }

        // POST api/<controller>?moduleid=x
        [HttpPost]
        [Authorize]
        public async Task<Models.WebhookEndpoint> Post([FromBody] Models.WebhookEndpoint endpoint, string moduleid)
        {
            if (endpoint != null
                && ModelState.IsValid
                && int.TryParse(moduleid, out var moduleId)
                && IsAuthorizedEntityId(EntityNames.Module, moduleId))
            {
                var result = await _endpointService.AddEndpointAsync(endpoint, moduleId);
                if (result == null)
                {
                    HttpContext.Response.StatusCode = (int)HttpStatusCode.BadRequest;
                }

                return result;
            }

            _logger.Log(LogLevel.Error, this, LogFunction.Security, "Unauthorized Webhook Endpoint Post Attempt {ModuleId}", moduleid);
            HttpContext.Response.StatusCode = (int)HttpStatusCode.Forbidden;
            return null;
        }

        // PUT api/<controller>/5?moduleid=x
        [HttpPut("{id}")]
        [Authorize]
        public async Task<Models.WebhookEndpoint> Put(int id, [FromBody] Models.WebhookEndpoint endpoint, string moduleid)
        {
            if (endpoint != null
                && endpoint.WebhookEndpointId == id
                && ModelState.IsValid
                && int.TryParse(moduleid, out var moduleId)
                && IsAuthorizedEntityId(EntityNames.Module, moduleId))
            {
                var result = await _endpointService.UpdateEndpointAsync(endpoint, moduleId);
                if (result == null)
                {
                    HttpContext.Response.StatusCode = (int)HttpStatusCode.BadRequest;
                }

                return result;
            }

            _logger.Log(LogLevel.Error, this, LogFunction.Security, "Unauthorized Webhook Endpoint Put Attempt {WebhookEndpointId} {ModuleId}", id, moduleid);
            HttpContext.Response.StatusCode = (int)HttpStatusCode.Forbidden;
            return null;
        }

        // DELETE api/<controller>/5/6
        [HttpDelete("{id}/{moduleid}")]
        [Authorize]
        public async Task Delete(int id, int moduleid)
        {
            if (IsAuthorizedEntityId(EntityNames.Module, moduleid))
            {
                await _endpointService.DeleteEndpointAsync(id, moduleid);
                return;
            }

            _logger.Log(LogLevel.Error, this, LogFunction.Security, "Unauthorized Webhook Endpoint Delete Attempt {WebhookEndpointId} {ModuleId}", id, moduleid);
            HttpContext.Response.StatusCode = (int)HttpStatusCode.Forbidden;
        }

        // POST api/<controller>/5/secret/6
        [HttpPost("{id}/secret/{moduleid}")]
        [Authorize]
        public async Task<Models.WebhookEndpointSecretResult> RotateSecret(int id, int moduleid)
        {
            if (IsAuthorizedEntityId(EntityNames.Module, moduleid))
            {
                var result = await _endpointService.RotateSecretAsync(id, moduleid);
                if (result == null)
                {
                    HttpContext.Response.StatusCode = (int)HttpStatusCode.Forbidden;
                }

                return result;
            }

            _logger.Log(LogLevel.Error, this, LogFunction.Security, "Unauthorized Webhook Endpoint Secret Rotation Attempt {WebhookEndpointId} {ModuleId}", id, moduleid);
            HttpContext.Response.StatusCode = (int)HttpStatusCode.Forbidden;
            return null;
        }

        // POST api/<controller>/5/test/6
        [HttpPost("{id}/test/{moduleid}")]
        [Authorize]
        public async Task<Models.WebhookEndpointTestResult> TestEndpoint(int id, int moduleid)
        {
            if (IsAuthorizedEntityId(EntityNames.Module, moduleid))
            {
                var result = await _endpointService.TestEndpointAsync(id, moduleid);
                if (result == null)
                {
                    HttpContext.Response.StatusCode = (int)HttpStatusCode.BadRequest;
                }

                return result;
            }

            _logger.Log(LogLevel.Error, this, LogFunction.Security, "Unauthorized Webhook Endpoint Test Attempt {WebhookEndpointId} {ModuleId}", id, moduleid);
            HttpContext.Response.StatusCode = (int)HttpStatusCode.Forbidden;
            return null;
        }
    }
}
