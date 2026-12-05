using Informer.Core.Enums;
using Informer.Core.Models;

namespace Informer.Core.Services
{
    public class NavigationService
    {
        private readonly AppState _state;
        private readonly int _screensCount = Enum.GetValues<ScreenType>().Length;

        //Событие запроса принудительного обновления данных (при нажатии на центр джойстика)
        public event Action? ForceRefreshRequested;

        public NavigationService(AppState state)
        {
            _state = state;
        }

        public void HandleInput(InputAction action)
        {
            if (action == InputAction.None) return;

            //Кнопка KEY2 отвечает за включение/выключение спящего режима
            if (action == InputAction.Key2)
            {
                _state.IsSleepMode = !_state.IsSleepMode;
                return;
            }

            //Если экран спит, любое другое нажатие будет его
            if (_state.IsSleepMode)
            {
                _state.IsSleepMode = false;
                return;
            }

            switch(action)
            {
                case InputAction.Right:
                    _state.CurrentScreen = (ScreenType)(((int)_state.CurrentScreen + 1) % _screensCount);
                    _state.SubPage = 0;
                    break;
                case InputAction.Left:
                    _state.CurrentScreen = (ScreenType)(((int)_state.CurrentScreen - 1 + _screensCount) % _screensCount);
                    _state.SubPage = 0;
                    break;
                case InputAction.Down:
                    _state.SubPage = (_state.SubPage + 1) % 2;
                    break;
                case InputAction.Up:
                    _state.SubPage = (_state.SubPage - 1 + 2) % 2;
                    break;
                case InputAction.Key1:
                    _state.CurrentScreen = ScreenType.MainWeather;
                    _state.SubPage = 0;
                    break;
                case InputAction.CenterPress:
                case InputAction.Key3:
                    ForceRefreshRequested?.Invoke();
                    break;
            }
        }
    }
}
