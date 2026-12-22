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
    public class WebhookSubscriptionController : ModuleControllerBase
    {
        private readonly IWebhookSubscriptionService _subscriptionService;

        public WebhookSubscriptionController(
            IWebhookSubscriptionService subscriptionService,
            ILogManager logger,
            IHttpContextAccessor accessor) : base(logger, accessor)
        {
            _subscriptionService = subscriptionService;
        }

        // GET: api/<controller>?moduleid=x
        [HttpGet]
        [Authorize]
        public async Task<IEnumerable<Models.WebhookSubscription>> Get(string moduleid)
        {
            if (int.TryParse(moduleid, out var moduleId) && IsAuthorizedEntityId(EntityNames.Module, moduleId))
            {
                return await _subscriptionService.GetSubscriptionsAsync(moduleId);
            }

            _logger.Log(LogLevel.Error, this, LogFunction.Security, "Unauthorized Webhook Subscription Get Attempt {ModuleId}", moduleid);
            HttpContext.Response.StatusCode = (int)HttpStatusCode.Forbidden;
            return null;
        }

        // GET: api/<controller>/events?moduleid=x
        [HttpGet("events")]
        [Authorize]
        public async Task<IEnumerable<string>> GetRegisteredEventTypes(string moduleid)
        {
            if (int.TryParse(moduleid, out var moduleId) && IsAuthorizedEntityId(EntityNames.Module, moduleId))
            {
                return await _subscriptionService.GetRegisteredEventTypesAsync(moduleId);
            }

            _logger.Log(LogLevel.Error, this, LogFunction.Security, "Unauthorized Webhook Event Types Get Attempt {ModuleId}", moduleid);
            HttpContext.Response.StatusCode = (int)HttpStatusCode.Forbidden;
            return null;
        }

        // GET: api/<controller>/types?moduleid=x
        [HttpGet("types")]
        [Authorize]
        public async Task<IEnumerable<Models.WebhookEventTypeInfo>> GetEventTypes(string moduleid)
        {
            if (int.TryParse(moduleid, out var moduleId) && IsAuthorizedEntityId(EntityNames.Module, moduleId))
            {
                return await _subscriptionService.GetEventTypesAsync(moduleId);
            }

            _logger.Log(LogLevel.Error, this, LogFunction.Security, "Unauthorized Webhook Event Types Get Attempt {ModuleId}", moduleid);
            HttpContext.Response.StatusCode = (int)HttpStatusCode.Forbidden;
            return null;
        }

        // GET api/<controller>/5/6
        [HttpGet("{id}/{moduleid}")]
        [Authorize]
        public async Task<Models.WebhookSubscription> Get(int id, int moduleid)
        {
            if (!IsAuthorizedEntityId(EntityNames.Module, moduleid))
            {
                _logger.Log(LogLevel.Error, this, LogFunction.Security, "Unauthorized Webhook Subscription Get Attempt {WebhookSubscriptionId} {ModuleId}", id, moduleid);
                HttpContext.Response.StatusCode = (int)HttpStatusCode.Forbidden;
                return null;
            }

            var subscription = await _subscriptionService.GetSubscriptionAsync(id, moduleid);
            if (subscription == null)
            {
                HttpContext.Response.StatusCode = (int)HttpStatusCode.NotFound;
            }

            return subscription;
        }

        // POST api/<controller>?moduleid=x
        [HttpPost]
        [Authorize]
        public async Task<Models.WebhookSubscription> Post([FromBody] Models.WebhookSubscription subscription, string moduleid)
        {
            if (subscription != null
                && ModelState.IsValid
                && int.TryParse(moduleid, out var moduleId)
                && IsAuthorizedEntityId(EntityNames.Module, moduleId))
            {
                var result = await _subscriptionService.AddSubscriptionAsync(subscription, moduleId);
                if (result == null)
                {
                    HttpContext.Response.StatusCode = (int)HttpStatusCode.BadRequest;
                }

                return result;
            }

            _logger.Log(LogLevel.Error, this, LogFunction.Security, "Unauthorized Webhook Subscription Post Attempt {ModuleId}", moduleid);
            HttpContext.Response.StatusCode = (int)HttpStatusCode.Forbidden;
            return null;
        }

        // PUT api/<controller>/5?moduleid=x
        [HttpPut("{id}")]
        [Authorize]
        public async Task<Models.WebhookSubscription> Put(int id, [FromBody] Models.WebhookSubscription subscription, string moduleid)
        {
            if (subscription != null
                && subscription.WebhookSubscriptionId == id
                && ModelState.IsValid
                && int.TryParse(moduleid, out var moduleId)
                && IsAuthorizedEntityId(EntityNames.Module, moduleId))
            {
                var result = await _subscriptionService.UpdateSubscriptionAsync(subscription, moduleId);
                if (result == null)
                {
                    HttpContext.Response.StatusCode = (int)HttpStatusCode.BadRequest;
                }

                return result;
            }

            _logger.Log(LogLevel.Error, this, LogFunction.Security, "Unauthorized Webhook Subscription Put Attempt {WebhookSubscriptionId} {ModuleId}", id, moduleid);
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
                await _subscriptionService.DeleteSubscriptionAsync(id, moduleid);
                return;
            }

            _logger.Log(LogLevel.Error, this, LogFunction.Security, "Unauthorized Webhook Subscription Delete Attempt {WebhookSubscriptionId} {ModuleId}", id, moduleid);
            HttpContext.Response.StatusCode = (int)HttpStatusCode.Forbidden;
        }
    }
}
