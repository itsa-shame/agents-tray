using Traika.Domain.Config.Machines;
using Traika.Persistence.Entities.Machines;

namespace Traika.Persistence.Repositories.Machines;

/// <summary>machines, by id, in the order they were added.</summary>
internal sealed class MachineRepository(AppDbContext context)
    : OrderedEntityRepository<Machine, string, MachineEntity>(context), IMachineRepository
{
    protected override object[] KeyValues(string key)
    {
        return [key];
    }

    protected override string KeyOf(Machine item)
    {
        return item.Id;
    }

    protected override Machine? ToItem(MachineEntity entity)
    {
        return entity.ToMachine();
    }

    protected override MachineEntity ToEntity(Machine item)
    {
        return MachineEntity.From(item);
    }
}
