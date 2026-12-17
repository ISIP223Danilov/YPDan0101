using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;


//
namespace WSUniversalLib
{
    public class Calculation
    {
        /// <summary>
        /// Расчет целого количества условных единиц (упаковок) для закупки
        /// с учетом категории товара, поставщика и страхового запаса.
        /// </summary>
        public int GetQuantityForOrder(int categoryId, int supplierId, int count, float price, float discount)
        {
            // Проверка входных данных
            if (categoryId < 1 || categoryId > 3) return -1;
            if (supplierId < 1 || supplierId > 2) return -1;
            if (count <= 0) return -1;
            if (price <= 0) return -1;
            if (discount < 0 || discount > 100) return -1;

            // Коэффициент категории
            double categoryCoef;
            switch (categoryId)
            {
                case 1: categoryCoef = 1.15; break;
                case 2: categoryCoef = 1.40; break;
                case 3: categoryCoef = 2.05; break;
                default: return -1;
            }

            // Процент страхового запаса по поставщику
            double lossPercent;
            switch (supplierId)
            {
                case 1: lossPercent = 0.003; break; // 0.3%
                case 2: lossPercent = 0.0012; break; // 0.12%
                default: return -1;
            }

            // Цена с учетом скидки
            double priceWithDiscount = price * (1.0 - discount / 100.0);

            // Базовый объем закупки
            double baseVolume = count * priceWithDiscount * categoryCoef;

            // Учет страхового запаса
            double totalVolume = baseVolume / (1.0 - lossPercent);

            // Округление вверх
            return (int)Math.Ceiling(totalVolume);
        }
    }
}