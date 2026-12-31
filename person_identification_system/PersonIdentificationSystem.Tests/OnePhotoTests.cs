using PersonIdentificationSystem.Application.Faces.Commands.DeleteFace;
using PersonIdentificationSystem.Application.Faces.Commands.EnrollFace;
using PersonIdentificationSystem.Contracts.Recognition;
using PersonIdentificationSystem.Domain.Common;
using PersonIdentificationSystem.Domain.Persons;
using Xunit;
using FaceNotDetectedException = PersonIdentificationSystem.Application.Common.Exceptions.FaceNotDetectedException;

namespace PersonIdentificationSystem.Tests;

public sealed class OnePhotoTests
{
    private readonly Person ada = Person.Register("Ada Lovelace", null, DateTimeOffset.UnixEpoch);

    [Fact]
    public async Task A_new_photo_replaces_the_old_one()
    {
        var old = Face([1]);
        var added = Face([2]);
        var recognition = new FakeRecognition(added, old);

        await Enroll(recognition);

        Assert.Equal([old.TemplateId], recognition.Removed);
        Assert.Equal(added.Thumbnail, ada.Avatar);
    }

    [Fact]
    public async Task A_photo_without_a_face_keeps_the_old_one()
    {
        ada.ReplaceAvatar([1]);
        var recognition = new FakeRecognition(null, Face([1]));

        await Assert.ThrowsAsync<FaceNotDetectedException>(() => Enroll(recognition));

        Assert.Empty(recognition.Removed);
        Assert.Equal([1], ada.Avatar!);
    }

    [Fact]
    public async Task Deleting_the_photo_removes_every_template_and_the_picture()
    {
        ada.ReplaceAvatar([1]);
        var recognition = new FakeRecognition(null, Face([1]));

        await new DeleteFaceCommandHandler(new FakePersons(ada), recognition, new FakeUnitOfWork())
            .Handle(new DeleteFaceCommand(ada.Id), CancellationToken.None);

        Assert.True(recognition.PersonRemoved);
        Assert.Null(ada.Avatar);
    }

    private EnrolledFace Face(byte[] thumbnail) => new(Guid.NewGuid(), ada.Id, DateTimeOffset.UnixEpoch, thumbnail);

    private Task Enroll(IRecognitionService recognition) =>
        new EnrollFaceCommandHandler(new FakePersons(ada), recognition, new FakeUnitOfWork())
            .Handle(new EnrollFaceCommand(ada.Id, Stream.Null), CancellationToken.None);

    private sealed class FakeRecognition(EnrolledFace? added, EnrolledFace existing) : IRecognitionService
    {
        public List<Guid> Removed { get; } = [];

        public bool PersonRemoved { get; private set; }

        public Task<EnrolledFace?> EnrollAsync(Guid personId, Stream photo, CancellationToken cancellationToken) =>
            Task.FromResult(added);

        public Task<IReadOnlyList<EnrolledFace>> GetFacesAsync(IReadOnlyCollection<Guid> personIds, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<EnrolledFace>>(added is null ? [existing] : [existing, added]);

        public Task RemoveFaceAsync(Guid personId, Guid templateId, CancellationToken cancellationToken)
        {
            Removed.Add(templateId);
            return Task.CompletedTask;
        }

        public Task RemovePersonAsync(Guid personId, CancellationToken cancellationToken)
        {
            PersonRemoved = true;
            return Task.CompletedTask;
        }

        public Task<FaceMatch?> IdentifyPhotoAsync(Stream photo, CancellationToken cancellationToken) => throw new NotSupportedException();
    }

    private sealed class FakePersons(Person person) : IPersonRepository
    {
        public Task<Person?> GetByIdAsync(Guid id, CancellationToken cancellationToken) => Task.FromResult<Person?>(person);
        public Task<IReadOnlyList<Person>> GetPageAsync(int skip, int take, string? search, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<int> CountAsync(string? search, CancellationToken cancellationToken) => throw new NotSupportedException();
        public void Add(Person added) => throw new NotSupportedException();
        public void Remove(Person removed) => throw new NotSupportedException();
    }

    private sealed class FakeUnitOfWork : IUnitOfWork
    {
        public Task SaveChangesAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }
}
