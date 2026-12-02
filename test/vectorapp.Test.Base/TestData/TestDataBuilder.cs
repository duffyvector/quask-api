using vectorapp.EntityFrameworkCore;

namespace vectorapp.Test.Base.TestData;

public class TestDataBuilder
{
    private readonly vectorappDbContext _context;
    private readonly int _tenantId;

    public TestDataBuilder(vectorappDbContext context, int tenantId)
    {
        _context = context;
        _tenantId = tenantId;
    }

    public void Create()
    {
        new TestOrganizationUnitsBuilder(_context, _tenantId).Create();
        new TestSubscriptionPaymentBuilder(_context, _tenantId).Create();
        new TestEditionsBuilder(_context).Create();

        _context.SaveChanges();
    }
}
