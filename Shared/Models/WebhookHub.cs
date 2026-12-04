using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Oqtane.Models;

namespace StudioElf.Module.WebhookHub.Models
{
    [Table("StudioElfWebhookHub")]
    public class WebhookHub : ModelBase
    {
        [Key]
        public int WebhookHubId { get; set; }
        public int ModuleId { get; set; }
        public string Name { get; set; }
    }
}
