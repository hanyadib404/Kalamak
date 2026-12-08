using Kalamak.Domain.Common;

﻿namespace Kalamak.UnitTests;

public class UnitTest1
{
    [Fact]
    public void Test1()
    {
        Assert.True(true);
    }

    [Fact]
    public void SoftDelete_updates_audit_state()
    {
        var entity = new TestEntity();
        entity.SoftDelete();

        Assert.True(entity.IsDeleted);
        Assert.NotNull(entity.DeletedAt);
    }

    private sealed class TestEntity : BaseEntity { }
}
