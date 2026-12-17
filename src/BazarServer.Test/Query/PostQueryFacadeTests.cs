using BazarServer.Application.Query;
using BazarServer.Entity.Storage;
using BazarServer.Infrastructure.Repository;
using FluentAssertions;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace BazarServer.Application.Query.Tests
{
	[TestClass()]
	public class PostQueryFacadeTests
	{
		const string PostID = "post0000000000000000000000001";
		const string ViewerID = "viewer";

		static Mock<IPostRepository> CreatePostRepository()
		{
			var post = new Post { postID = PostID, userID = "author", content = "hello" };
			var mock = new Mock<IPostRepository>();
			mock.Setup(x => x.GetPostsAsync(It.IsAny<List<string>>()))
				.ReturnsAsync(new Dictionary<string, Post> { [PostID] = post });
			mock.Setup(x => x.GetPostStatisticAsync(It.IsAny<List<string>>()))
				.ReturnsAsync(new Dictionary<string, PostStatistic> { [PostID] = new PostStatistic(PostID) });
			mock.Setup(x => x.GetPostLikeAsync(It.IsAny<string>(), It.IsAny<List<string>>()))
				.ReturnsAsync(new Dictionary<string, bool> { [PostID] = false });
			mock.Setup(x => x.GetPostBookmarkAsync(It.IsAny<string>(), It.IsAny<List<string>>()))
				.ReturnsAsync(new Dictionary<string, bool> { [PostID] = false });
			return mock;
		}

		static NotifyMessage MakeNotify(string notifyID, string notifyType, string fromWho, string fromWhere = PostID)
		{
			return new NotifyMessage
			{
				notifyID = notifyID,
				userID = ViewerID,
				notifyTime = 100,
				notifyType = notifyType,
				fromWho = fromWho,
				fromWhere = fromWhere,
			};
		}

		[TestMethod()]
		public async Task ConvertNotifyIgnoresDupTest()
		{
			var mock = CreatePostRepository();
			var notis = new List<NotifyMessage>
			{
				MakeNotify("n1", "Like", "fanA"),
				MakeNotify("n2", "Like", "fanA"),
				MakeNotify("n3", "Like", "fanB"),
			};

			var ret = await PostQueryFacade.ConvertNotify(mock.Object, ViewerID, notis);

			ret.Should().HaveCount(2);
			ret.Select(x => x.noti.notifyID).Should().Equal("n1", "n3");
		}

		[TestMethod()]
		public async Task ConvertNotifySkipsMissingPostTest()
		{
			var mock = CreatePostRepository();
			var notis = new List<NotifyMessage>
			{
				MakeNotify("n1", "Like", "fanA", "missingPostID"),
			};

			var ret = await PostQueryFacade.ConvertNotify(mock.Object, ViewerID, notis);

			ret.Should().BeEmpty();
		}

		[TestMethod()]
		public async Task ConvertNotifySetsReplyFlagTest()
		{
			var mock = CreatePostRepository();
			var notis = new List<NotifyMessage>
			{
				MakeNotify("n1", "Reply", "fanA"),
				MakeNotify("n2", "Mention", "fanB"),
			};

			var ret = await PostQueryFacade.ConvertNotify(mock.Object, ViewerID, notis);

			ret.Should().HaveCount(2);
			ret[0].isDirectReplyTo.Should().BeTrue();
			ret[1].isDirectReplyTo.Should().BeFalse();
			ret[0].postDto.post.postID.Should().Be(PostID);
		}
	}
}
