using Informer.Core.Enums;

namespace Informer.Core.Interfaces
{
    public interface IInputController
    {
        //Событие нажатия кнопки или отклонения джойстика
        event Action<InputAction>? ActionTriggered;

        //Запуск фонового прослушивания нажатий
        Task StartListeningAsync(CancellationToken cancellationToken);
    }
}
