using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using DocumentApproval.Application.Services;
using DocumentApproval.Domain.Entities;
using Xunit;

namespace DocumentApproval.UnitTests;

public class ApprovalRulesTests
{
    private static Document CreateDocument()
    {
        return new Document(
            "owner-1",
            "Approval Test");
    }

    private static DocumentVersion CreateVersion(
        Document document,
        bool completed = true)
    {
        var version = new DocumentVersion(
            document.Id,
            document.CurrentVersionNumber,
            "test.pdf",
            "test-storage.pdf",
            "application/pdf",
            1024);

        if (completed)
        {
            version.MarkAsProcessing();

            version.MarkAsCompleted(
                new string('a', 64),
                "application/pdf",
                1024);
        }

        return version;
    }

    [Fact]
    public void AssignedApprover_CanApproveCompletedVersion()
    {
        var document = CreateDocument();
        var version = CreateVersion(document);

        Assert.True(ApprovalRules.CanDecide(
            document,
            version,
            "approver-1",
            true,
            true));
    }

    [Fact]
    public void PendingVersion_CannotBeApproved()
    {
        var document = CreateDocument();

        var version = CreateVersion(
            document,
            completed: false);

        Assert.False(ApprovalRules.CanDecide(
            document,
            version,
            "approver-1",
            true,
            true));
    }

    [Fact]
    public void UnassignedApprover_CannotApprove()
    {
        var document = CreateDocument();
        var version = CreateVersion(document);

        Assert.False(ApprovalRules.CanDecide(
            document,
            version,
            "approver-1",
            true,
            false));
    }

    [Fact]
    public void UserWithoutApproverRole_CannotApprove()
    {
        var document = CreateDocument();
        var version = CreateVersion(document);

        Assert.False(ApprovalRules.CanDecide(
            document,
            version,
            "user-2",
            false,
            true));
    }

    [Fact]
    public void Owner_CannotApproveOwnDocument()
    {
        var document = CreateDocument();
        var version = CreateVersion(document);

        Assert.False(ApprovalRules.CanDecide(
            document,
            version,
            "owner-1",
            true,
            true));
    }

    [Fact]
    public void ApprovedDocument_CannotBeDecidedAgain()
    {
        var document = CreateDocument();
        var version = CreateVersion(document);

        document.Approve();

        Assert.False(ApprovalRules.CanDecide(
            document,
            version,
            "approver-1",
            true,
            true));
    }

    [Fact]
    public void RejectedDocument_CannotBeDecidedAgain()
    {
        var document = CreateDocument();
        var version = CreateVersion(document);

        document.Reject("Invalid information.");

        Assert.False(ApprovalRules.CanDecide(
            document,
            version,
            "approver-1",
            true,
            true));
    }

    [Fact]
    public void OldVersion_CannotBeApproved()
    {
        var document = CreateDocument();
        var oldVersion = CreateVersion(document);

        document.StartNewVersion();

        Assert.False(ApprovalRules.CanDecide(
            document,
            oldVersion,
            "approver-1",
            true,
            true));
    }

    [Fact]
    public void NewCompletedVersion_CanBeApproved()
    {
        var document = CreateDocument();

        document.Approve();
        document.StartNewVersion();

        var newVersion = CreateVersion(document);

        Assert.True(ApprovalRules.CanDecide(
            document,
            newVersion,
            "approver-1",
            true,
            true));
    }

    [Fact]
    public void VersionFromAnotherDocument_CannotBeApproved()
    {
        var document = CreateDocument();
        var anotherDocument = CreateDocument();

        var version = CreateVersion(
            anotherDocument);

        Assert.False(ApprovalRules.CanDecide(
            document,
            version,
            "approver-1",
            true,
            true));
    }
}

