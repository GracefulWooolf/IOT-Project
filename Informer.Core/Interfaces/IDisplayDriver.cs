using Informer.Core.Models;

namespace Informer.Core.Interfaces
{
    public interface IDisplayDriver
    {
        //Отрисовка актуального состаяния на экране
        void Render(AppState state);

        //Очистить/погасить дисплей
        void Clear();
    }
}
