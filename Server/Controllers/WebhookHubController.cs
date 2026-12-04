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
    public class WebhookHubController : ModuleControllerBase
    {
        private readonly IWebhookHubService _WebhookHubService;

        public WebhookHubController(IWebhookHubService WebhookHubService, ILogManager logger, IHttpContextAccessor accessor) : base(logger, accessor)
        {
            _WebhookHubService = WebhookHubService;
        }

        // GET: api/<controller>?moduleid=x
        [HttpGet]
        [Authorize(Policy = PolicyNames.ViewModule)]
        public async Task<IEnumerable<Models.WebhookHub>> Get(string moduleid)
        {
            int ModuleId;
            if (int.TryParse(moduleid, out ModuleId) && IsAuthorizedEntityId(EntityNames.Module, ModuleId))
            {
                return await _WebhookHubService.GetWebhookHubsAsync(ModuleId);
            }
            else
            {
                _logger.Log(LogLevel.Error, this, LogFunction.Security, "Unauthorized WebhookHub Get Attempt {ModuleId}", moduleid);
                HttpContext.Response.StatusCode = (int)HttpStatusCode.Forbidden;
                return null;
            }
        }

        // GET api/<controller>/5
        [HttpGet("{id}/{moduleid}")]
        [Authorize(Policy = PolicyNames.ViewModule)]
        public async Task<Models.WebhookHub> Get(int id, int moduleid)
        {
            Models.WebhookHub WebhookHub = await _WebhookHubService.GetWebhookHubAsync(id, moduleid);
            if (WebhookHub != null && IsAuthorizedEntityId(EntityNames.Module, WebhookHub.ModuleId))
            {
                return WebhookHub;
            }
            else
            { 
                _logger.Log(LogLevel.Error, this, LogFunction.Security, "Unauthorized WebhookHub Get Attempt {WebhookHubId} {ModuleId}", id, moduleid);
                HttpContext.Response.StatusCode = (int)HttpStatusCode.Forbidden;
                return null;
            }
        }

        // POST api/<controller>
        [HttpPost]
        [Authorize(Policy = PolicyNames.EditModule)]
        public async Task<Models.WebhookHub> Post([FromBody] Models.WebhookHub WebhookHub)
        {
            if (ModelState.IsValid && IsAuthorizedEntityId(EntityNames.Module, WebhookHub.ModuleId))
            {
                WebhookHub = await _WebhookHubService.AddWebhookHubAsync(WebhookHub);
            }
            else
            {
                _logger.Log(LogLevel.Error, this, LogFunction.Security, "Unauthorized WebhookHub Post Attempt {WebhookHub}", WebhookHub);
                HttpContext.Response.StatusCode = (int)HttpStatusCode.Forbidden;
                WebhookHub = null;
            }
            return WebhookHub;
        }

        // PUT api/<controller>/5
        [HttpPut("{id}")]
        [Authorize(Policy = PolicyNames.EditModule)]
        public async Task<Models.WebhookHub> Put(int id, [FromBody] Models.WebhookHub WebhookHub)
        {
            if (ModelState.IsValid && WebhookHub.WebhookHubId == id && IsAuthorizedEntityId(EntityNames.Module, WebhookHub.ModuleId))
            {
                WebhookHub = await _WebhookHubService.UpdateWebhookHubAsync(WebhookHub);
            }
            else
            {
                _logger.Log(LogLevel.Error, this, LogFunction.Security, "Unauthorized WebhookHub Put Attempt {WebhookHub}", WebhookHub);
                HttpContext.Response.StatusCode = (int)HttpStatusCode.Forbidden;
                WebhookHub = null;
            }
            return WebhookHub;
        }

        // DELETE api/<controller>/5
        [HttpDelete("{id}/{moduleid}")]
        [Authorize(Policy = PolicyNames.EditModule)]
        public async Task Delete(int id, int moduleid)
        {
            Models.WebhookHub WebhookHub = await _WebhookHubService.GetWebhookHubAsync(id, moduleid);
            if (WebhookHub != null && IsAuthorizedEntityId(EntityNames.Module, WebhookHub.ModuleId))
            {
                await _WebhookHubService.DeleteWebhookHubAsync(id, WebhookHub.ModuleId);
            }
            else
            {
                _logger.Log(LogLevel.Error, this, LogFunction.Security, "Unauthorized WebhookHub Delete Attempt {WebhookHubId} {ModuleId}", id, moduleid);
                HttpContext.Response.StatusCode = (int)HttpStatusCode.Forbidden;
            }
        }
    }
}
