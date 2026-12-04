using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Oqtane.Modules;
using Oqtane.Models;
using Oqtane.Infrastructure;
using Oqtane.Interfaces;
using Oqtane.Enums;
using Oqtane.Repository;
using StudioElf.Module.WebhookHub.Repository;
using System.Threading.Tasks;

namespace StudioElf.Module.WebhookHub.Manager
{
    public class WebhookHubManager : MigratableModuleBase, IInstallable, IPortable, ISearchable
    {
        private readonly IWebhookHubRepository _WebhookHubRepository;
        private readonly IDBContextDependencies _DBContextDependencies;

        public WebhookHubManager(IWebhookHubRepository WebhookHubRepository, IDBContextDependencies DBContextDependencies)
        {
            _WebhookHubRepository = WebhookHubRepository;
            _DBContextDependencies = DBContextDependencies;
        }

        public bool Install(Tenant tenant, string version)
        {
            return Migrate(new WebhookHubContext(_DBContextDependencies), tenant, MigrationType.Up);
        }

        public bool Uninstall(Tenant tenant)
        {
            return Migrate(new WebhookHubContext(_DBContextDependencies), tenant, MigrationType.Down);
        }

        public string ExportModule(Oqtane.Models.Module module)
        {
            string content = "";
            List<Models.WebhookHub> WebhookHubs = _WebhookHubRepository.GetWebhookHubs(module.ModuleId).ToList();
            if (WebhookHubs != null)
            {
                content = JsonSerializer.Serialize(WebhookHubs);
            }
            return content;
        }

        public void ImportModule(Oqtane.Models.Module module, string content, string version)
        {
            List<Models.WebhookHub> WebhookHubs = null;
            if (!string.IsNullOrEmpty(content))
            {
                WebhookHubs = JsonSerializer.Deserialize<List<Models.WebhookHub>>(content);
            }
            if (WebhookHubs != null)
            {
                foreach(var WebhookHub in WebhookHubs)
                {
                    _WebhookHubRepository.AddWebhookHub(new Models.WebhookHub { ModuleId = module.ModuleId, Name = WebhookHub.Name });
                }
            }
        }

        public Task<List<SearchContent>> GetSearchContentsAsync(PageModule pageModule, DateTime lastIndexedOn)
        {
           var searchContentList = new List<SearchContent>();

           foreach (var WebhookHub in _WebhookHubRepository.GetWebhookHubs(pageModule.ModuleId))
           {
               if (WebhookHub.ModifiedOn >= lastIndexedOn)
               {
                   searchContentList.Add(new SearchContent
                   {
                       EntityName = "StudioElfWebhookHub",
                       EntityId = WebhookHub.WebhookHubId.ToString(),
                       Title = WebhookHub.Name,
                       Body = WebhookHub.Name,
                       ContentModifiedBy = WebhookHub.ModifiedBy,
                       ContentModifiedOn = WebhookHub.ModifiedOn
                   });
               }
           }

           return Task.FromResult(searchContentList);
        }
    }
}
