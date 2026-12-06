using System;
using System.Collections.Generic;
using System.Text;

namespace fc_automation.api
{
    /// <summary>
    /// Schnittstelle des Leitsteuerungssystems
    /// </summary>
    internal interface IControlSystem
    {
        void SetEmptyPlaceSensor(bool value);
        bool GetEmptyPlaceSensor();

        void SetFullPlaceSensor(bool value);
        bool GetFullPlaceSensor();

        /// <summary>
        /// Ruft den Callback einmalig nach Ablauf der Zeit auf, returniert die Timer-ID
        /// </summary>
        /// <param name="seconds"></param>
        /// <param name="callback"></param>
        /// <returns></returns>
        int StartTimer(int seconds, Action callback);

        /// <summary>
        /// Löscht einen noch laufenden Timer
        /// </summary>
        /// <param name="id">Timer-ID</param>
        void KillTimer(int id);
    }
}
