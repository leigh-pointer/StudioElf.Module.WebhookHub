using Microsoft.JSInterop;
using System.Threading.Tasks;

namespace StudioElf.Module.WebhookHub
{
    public class Interop
    {
        private readonly IJSRuntime _jsRuntime;

        public Interop(IJSRuntime jsRuntime)
        {
            _jsRuntime = jsRuntime;
        }
    }
}
