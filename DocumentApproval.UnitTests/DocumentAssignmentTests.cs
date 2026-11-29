using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using DocumentApproval.Domain.Entities;
using Xunit;

namespace DocumentApproval.UnitTests;

public class DocumentAssignmentTests
{
    [Fact]
    public void ValidAssignment_ShouldBeCreated()
    {
        var documentId = Guid.NewGuid();

        var assignment = new DocumentAssignment(
            documentId,
            "approver-1",
            "admin-1");

        Assert.Equal(
            documentId,
            assignment.DocumentId);

        Assert.Equal(
            "approver-1",
            assignment.ApproverId);

        Assert.Equal(
            "admin-1",
            assignment.AssignedById);
    }

    [Fact]
    public void EmptyDocumentId_ShouldBeRejected()
    {
        Assert.Throws<ArgumentException>(() =>
            new DocumentAssignment(
                Guid.Empty,
                "approver-1",
                "admin-1"));
    }

    [Fact]
    public void EmptyApproverId_ShouldBeRejected()
    {
        Assert.Throws<ArgumentException>(() =>
            new DocumentAssignment(
                Guid.NewGuid(),
                "",
                "admin-1"));
    }

    [Fact]
    public void EmptyAdminId_ShouldBeRejected()
    {
        Assert.Throws<ArgumentException>(() =>
            new DocumentAssignment(
                Guid.NewGuid(),
                "approver-1",
                ""));
    }
}
