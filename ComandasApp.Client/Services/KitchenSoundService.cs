using Microsoft.JSInterop;

namespace ComandasApp.Client.Services
{
    public class KitchenSoundService
    {
        private readonly IJSRuntime _js;

        public KitchenSoundService(IJSRuntime js)
        {
            _js = js;
        }

        public bool IsMuted { get; private set; }

        public async Task InitializeAsync()
        {
            try
            {
                IsMuted = await _js.InvokeAsync<bool>("kitchenAudio.isMuted");
            }
            catch
            {
                IsMuted = false;
            }
        }

        public async Task<bool> ToggleMuteAsync()
        {
            IsMuted = !IsMuted;
            try
            {
                await _js.InvokeVoidAsync("kitchenAudio.setMuted", IsMuted);
                if (!IsMuted)
                {
                    await _js.InvokeAsync<bool>("kitchenAudio.playNewOrder");
                }
            }
            catch
            {
                // Ignorar si Web Audio no está disponible
            }

            return IsMuted;
        }

        public async Task PlayNewOrderAsync()
        {
            if (IsMuted) return;
            try
            {
                await _js.InvokeAsync<bool>("kitchenAudio.playNewOrder");
            }
            catch
            {
                // Ignorar si el navegador aún no desbloquea audio
            }
        }

        public async Task PlayOrderUpdatedAsync()
        {
            if (IsMuted) return;
            try
            {
                await _js.InvokeAsync<bool>("kitchenAudio.playOrderUpdated");
            }
            catch
            {
                // Ignorar si el navegador aún no desbloquea audio
            }
        }
    }
}
