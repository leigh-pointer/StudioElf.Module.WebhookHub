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
    public class WebhookDeliveryController : ModuleControllerBase
    {
        private readonly IWebhookDeliveryService _deliveryService;

        public WebhookDeliveryController(
            IWebhookDeliveryService deliveryService,
            ILogManager logger,
            IHttpContextAccessor accessor) : base(logger, accessor)
        {
            _deliveryService = deliveryService;
        }

        // GET: api/<controller>?moduleid=x
        [HttpGet]
        [Authorize(Policy = PolicyNames.ViewModule)]
        public async Task<IEnumerable<Models.WebhookDelivery>> Get(string moduleid)
        {
            if (int.TryParse(moduleid, out var moduleId) && IsAuthorizedEntityId(EntityNames.Module, moduleId))
            {
                return await _deliveryService.GetDeliveriesAsync(moduleId);
            }

            _logger.Log(LogLevel.Error, this, LogFunction.Security, "Unauthorized Webhook Delivery Get Attempt {ModuleId}", moduleid);
            HttpContext.Response.StatusCode = (int)HttpStatusCode.Forbidden;
            return null;
        }

        // GET: api/<controller>/5/attempts/6
        [HttpGet("{id}/attempts/{moduleid}")]
        [Authorize(Policy = PolicyNames.ViewModule)]
        public async Task<IEnumerable<Models.WebhookDeliveryAttempt>> GetAttempts(int id, int moduleid)
        {
            if (IsAuthorizedEntityId(EntityNames.Module, moduleid))
            {
                return await _deliveryService.GetAttemptsAsync(id, moduleid);
            }

            _logger.Log(LogLevel.Error, this, LogFunction.Security, "Unauthorized Webhook Delivery Attempt Get Attempt {WebhookDeliveryId} {ModuleId}", id, moduleid);
            HttpContext.Response.StatusCode = (int)HttpStatusCode.Forbidden;
            return null;
        }
    }
}
