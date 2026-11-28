using System;
using Microsoft.Phone.Scheduler;
using ScuolaOnLine.Api;

namespace ScuolaOnLine.Agent
{
    /// <summary>
    /// Agente periodico (~30 minuti): rilegge i compiti e i voti con le credenziali
    /// cifrate e aggiorna la tile. Ha al massimo 25 secondi di esecuzione.
    /// </summary>
    public class ScheduledAgent : ScheduledTaskAgent
    {
        protected override void OnInvoke(ScheduledTask task)
        {
            AppLog.Info("agent", "Agente periodico avviato" + (task == null ? String.Empty : ": " + task.Name));
            try
            {
                TileService.RefreshInBackground();
            }
            catch (Exception ex)
            {
                AppLog.Error("agent", "Aggiornamento della tile in background non riuscito", ex);
            }

            NotifyComplete();
        }
    }
}
