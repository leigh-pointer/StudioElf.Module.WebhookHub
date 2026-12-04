using Microsoft.EntityFrameworkCore;
using System.Linq;
using System.Collections.Generic;
using Oqtane.Modules;

namespace StudioElf.Module.WebhookHub.Repository
{
    public interface IWebhookHubRepository
    {
        IEnumerable<Models.WebhookHub> GetWebhookHubs(int ModuleId);
        Models.WebhookHub GetWebhookHub(int WebhookHubId);
        Models.WebhookHub GetWebhookHub(int WebhookHubId, bool tracking);
        Models.WebhookHub AddWebhookHub(Models.WebhookHub WebhookHub);
        Models.WebhookHub UpdateWebhookHub(Models.WebhookHub WebhookHub);
        void DeleteWebhookHub(int WebhookHubId);
    }

    public class WebhookHubRepository : IWebhookHubRepository, ITransientService
    {
        private readonly IDbContextFactory<WebhookHubContext> _factory;

        public WebhookHubRepository(IDbContextFactory<WebhookHubContext> factory)
        {
            _factory = factory;
        }

        public IEnumerable<Models.WebhookHub> GetWebhookHubs(int ModuleId)
        {
            using var db = _factory.CreateDbContext();
            return db.WebhookHub
		.Where(item => item.ModuleId == ModuleId)
		.AsNoTracking()
		.ToList();
        }

        public Models.WebhookHub GetWebhookHub(int WebhookHubId)
        {
            return GetWebhookHub(WebhookHubId, false);
        }

        public Models.WebhookHub GetWebhookHub(int WebhookHubId, bool tracking)
        {
            using var db = _factory.CreateDbContext();
            if (tracking)
            {
                return db.WebhookHub
		    .Find(WebhookHubId);
            }
            else
            {
                return db.WebhookHub
		    .AsNoTracking()
		    .FirstOrDefault(item => item.WebhookHubId == WebhookHubId);
            }
        }

        public Models.WebhookHub AddWebhookHub(Models.WebhookHub WebhookHub)
        {
            using var db = _factory.CreateDbContext();
            db.WebhookHub.Add(WebhookHub);
            db.SaveChanges();
            return WebhookHub;
        }

        public Models.WebhookHub UpdateWebhookHub(Models.WebhookHub WebhookHub)
        {
            using var db = _factory.CreateDbContext();
            db.Entry(WebhookHub).State = EntityState.Modified;
            db.SaveChanges();
            return WebhookHub;
        }

        public void DeleteWebhookHub(int WebhookHubId)
        {
            using var db = _factory.CreateDbContext();
            Models.WebhookHub WebhookHub = db.WebhookHub.Find(WebhookHubId);
            db.WebhookHub.Remove(WebhookHub);
            db.SaveChanges();
        }
    }
}
