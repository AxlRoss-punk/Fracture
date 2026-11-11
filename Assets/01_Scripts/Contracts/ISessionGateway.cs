using System;

namespace Fracture.Contracts
{
    /// <summary>
    /// Puerto cooperativo no bloqueante. La solicitud no confirma conexión ni carga;
    /// el resultado se publica en Current y SessionStateChanged, en el hilo del consumidor.
    /// Publica snapshots en orden y descarta callbacks de operaciones anteriores tras cerrar;
    /// cada fallo, incluso si repite el motivo anterior, notifica su resultado.
    /// Individual se compone aparte y no necesita este puerto.
    /// </summary>
    public interface ISessionGateway
    {
        SessionSnapshot Current { get; }
        event Action<SessionSnapshot> SessionStateChanged;

        /// <summary>
        /// Solicita crear como host con dos plazas, incluido el host. Requiere request.IsValid.
        /// Solo se admite desde Inactive; solicitudes mientras hay sesión no abren otra.
        /// </summary>
        void RequestHost(in SessionRequest request);

        /// <summary>Solicita entrar como cliente por nombre; mismas precondiciones que RequestHost.</summary>
        void RequestJoin(in SessionRequest request);

        /// <summary>
        /// Sale o cancela una conexión/carga pendiente. Es idempotente en Closing/Inactive.
        /// Inactive solo se publica tras limpiar la sesión; cancelar termina con Cancelled.
        /// </summary>
        void RequestLeave();
    }
}
