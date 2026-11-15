using Splitwise.BLL.Dtos;

namespace Splitwise.BLL.Services;

public static class DebtSimplifier
{
    // balances: userId -> баланс (+ йому винні, - він винен).
    // Жадібно зводимо найбільшого боржника з найбільшим кредитором -> мінімум переказів.
    public static List<DebtDto> Simplify(IDictionary<string, decimal> balances)
    {
        var creditors = balances.Where(x => x.Value > 0)
            .OrderByDescending(x => x.Value)
            .Select(x => (Id: x.Key, Amount: x.Value)).ToList();
        var debtors = balances.Where(x => x.Value < 0)
            .OrderBy(x => x.Value)
            .Select(x => (Id: x.Key, Amount: -x.Value)).ToList();

        var result = new List<DebtDto>();
        int i = 0, j = 0;

        while (i < debtors.Count && j < creditors.Count)
        {
            var pay = Math.Min(debtors[i].Amount, creditors[j].Amount);
            result.Add(new DebtDto(debtors[i].Id, creditors[j].Id, pay));

            debtors[i] = (debtors[i].Id, debtors[i].Amount - pay);
            creditors[j] = (creditors[j].Id, creditors[j].Amount - pay);

            if (debtors[i].Amount == 0) i++;
            if (creditors[j].Amount == 0) j++;
        }

        return result;
    }
}
