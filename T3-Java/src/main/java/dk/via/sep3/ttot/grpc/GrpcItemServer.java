package dk.via.sep3.ttot.grpc;

import dk.via.sep3.ttot.model.Item;
import dk.via.sep3.ttot.model.User;
import dk.via.sep3.ttot.repository.UserRepository;
import dk.via.sep3.ttot.repository.ItemSearchRepository;
import dk.via.sep3.ttot.service.ItemService;
import io.grpc.Status;
import io.grpc.stub.StreamObserver;
import org.slf4j.Logger;
import org.slf4j.LoggerFactory;
import org.springframework.grpc.server.service.GrpcService;
import ttot.grpc.CreateItemRequest;
import ttot.grpc.DeleteItemReply;
import ttot.grpc.DeleteItemRequest;
import ttot.grpc.SetItemGoneRequest;
import ttot.grpc.GetAllItemsRequest;
import ttot.grpc.GetItemByIdRequest;
import ttot.grpc.GetItemsPageRequest;
import ttot.grpc.ItemPage;
import ttot.grpc.SearchUploadersRequest;
import ttot.grpc.UploaderList;
import ttot.grpc.UploaderMessage;
import ttot.grpc.ItemList;
import ttot.grpc.ItemMessage;
import ttot.grpc.ItemServiceGrpc;
import ttot.grpc.UpdateItemRequest;

import java.time.LocalDate;
import java.time.format.DateTimeParseException;
import java.util.Collection;
import java.util.List;
import java.util.Map;
import java.util.Objects;
import java.util.stream.Collectors;
import java.util.Optional;

@GrpcService
public class GrpcItemServer extends ItemServiceGrpc.ItemServiceImplBase
{
  private static final Logger LOG = LoggerFactory.getLogger(GrpcItemServer.class.getName());

  private final ItemService itemService;
  private final UserRepository userRepository;

  public GrpcItemServer(ItemService itemService, UserRepository userRepository)
  {
    this.itemService = itemService;
    this.userRepository = userRepository;
  }

  private Map<Integer, String> usernamesFor(Collection<Item> items)
  {
    List<Integer> ids = items.stream().map(Item::getUploaderId).filter(Objects::nonNull).distinct().toList();
    if (ids.isEmpty()) return Map.of();
    return userRepository.findAllById(ids).stream()
        .collect(Collectors.toMap(User::getId, u -> u.getUsername() == null ? "" : u.getUsername(), (a, b) -> a));
  }

  private ItemMessage toProto(Item item)
  {
    return ItemMapper.toProto(item, usernamesFor(List.of(item)));
  }

  @Override
  public void getAllItems(GetAllItemsRequest request, StreamObserver<ItemList> responseObserver)
  {
    try
    {
      List<Item> items = itemService.getAllVisible();
      Map<Integer, String> names = usernamesFor(items);

      ItemList.Builder listBuilder = ItemList.newBuilder();
      for (Item item : items)
      {
        listBuilder.addItems(ItemMapper.toProto(item, names));
      }

      responseObserver.onNext(listBuilder.build());
      LOG.info("GetAllItems: sent {} items", items.size());
      responseObserver.onCompleted();
    }
    catch (Exception e)
    {
      // send the real reason to the C# side instead of a vague "Unknown" status
      LOG.error("GetAllItems failed", e);
      responseObserver.onError(Status.INTERNAL
          .withDescription("Items ain't loading go check the whole code base loser: " + e.getMessage())
          .withCause(e)
          .asRuntimeException());
    }
  }

  @Override
  public void getItemsPage(GetItemsPageRequest request, StreamObserver<ItemPage> responseObserver)
  {
    try
    {
      ItemSearchRepository.Filter filter = new ItemSearchRepository.Filter(
          request.getSearch(),
          parseDate(request.getDateFrom()),
          parseDate(request.getDateTo()),
          request.getCategoryId() > 0 ? request.getCategoryId() : null,
          request.getUploaderId() > 0 ? request.getUploaderId() : null,
          request.getHasNear() ? request.getNearLat() : null,
          request.getHasNear() ? request.getNearLng() : null,
          request.getHasNear() && request.getRadiusKm() > 0 ? request.getRadiusKm() : null,
          request.getSort(),
          itemService.goneCutoff());

      ItemSearchRepository.PageResult result =
          itemService.getPage(filter, request.getPage(), request.getPageSize());

      Map<Integer, String> names = usernamesFor(result.items());
      ItemPage.Builder builder = ItemPage.newBuilder().setTotalCount((int) result.totalCount());
      for (Item item : result.items())
      {
        builder.addItems(ItemMapper.toProto(item, names));
      }

      responseObserver.onNext(builder.build());
      LOG.info("GetItemsPage: page {} -> {} of {} items", request.getPage(), result.items().size(), result.totalCount());
      responseObserver.onCompleted();
    }
    catch (IllegalArgumentException e)
    {
      responseObserver.onError(Status.INVALID_ARGUMENT.withDescription(e.getMessage()).asRuntimeException());
    }
    catch (Exception e)
    {
      LOG.error("GetItemsPage failed", e);
      responseObserver.onError(Status.INTERNAL
          .withDescription("could not load items: " + e.getMessage())
          .withCause(e)
          .asRuntimeException());
    }
  }

  @Override
  public void getItemById(GetItemByIdRequest request, StreamObserver<ItemMessage> responseObserver)
  {
    try
    {
      Optional<Item> item = itemService.getById(request.getId());
      if (item.isEmpty())
      {
        responseObserver.onError(Status.NOT_FOUND
            .withDescription("item with id " + request.getId() + " not found")
            .asRuntimeException());
        return;
      }
      responseObserver.onNext(toProto(item.get()));
      responseObserver.onCompleted();
    }
    catch (Exception e)
    {
      LOG.error("GetItemById failed", e);
      responseObserver.onError(Status.INTERNAL
          .withDescription("could not load item: " + e.getMessage())
          .withCause(e)
          .asRuntimeException());
    }
  }

  @Override
  public void searchUploaders(SearchUploadersRequest request, StreamObserver<UploaderList> responseObserver)
  {
    try
    {
      UploaderList.Builder builder = UploaderList.newBuilder();
      for (ItemSearchRepository.UploaderSummary u :
          itemService.searchUploaders(request.getQuery(), request.getLimit() > 0 ? request.getLimit() : 8))
      {
        builder.addUploaders(UploaderMessage.newBuilder()
            .setId(u.id())
            .setUsername(u.username() == null ? "" : u.username())
            .setItemCount(u.itemCount())
            .build());
      }
      responseObserver.onNext(builder.build());
      responseObserver.onCompleted();
    }
    catch (Exception e)
    {
      LOG.error("SearchUploaders failed", e);
      responseObserver.onError(Status.INTERNAL
          .withDescription("could not search users: " + e.getMessage())
          .withCause(e)
          .asRuntimeException());
    }
  }

  private static LocalDate parseDate(String value)
  {
    if (value == null || value.isBlank()) return null;
    try
    {
      return LocalDate.parse(value);
    }
    catch (DateTimeParseException e)
    {
      throw new IllegalArgumentException("bad date: " + value);
    }
  }

  @Override
  public void createItem(CreateItemRequest request, StreamObserver<ItemMessage> responseObserver)
  {
    try
    {
      Item item = new Item(request.getName(), request.getDescription(), request.getCategoryId(), null,
          request.getLocation(), request.getLatitude(), request.getLongitude(), request.getUploaderId());
      Item saved = itemService.save(item);

      responseObserver.onNext(toProto(saved));
      LOG.info("CreateItem: created {}", saved);
      responseObserver.onCompleted();
    }
    catch (Exception e)
    {
      LOG.error("CreateItem failed", e);
      responseObserver.onError(Status.INTERNAL
          .withDescription("could not create item: " + e.getMessage())
          .withCause(e)
          .asRuntimeException());
    }
  }

  @Override
  public void updateItem(UpdateItemRequest request, StreamObserver<ItemMessage> responseObserver)
  {
    try
    {
      Optional<Item> updated = itemService.update(request.getId(), request.getName(),
          request.getDescription(), request.getCategoryId(), request.getLocation(),
          request.getLatitude(), request.getLongitude());

      if (updated.isEmpty())
      {
        LOG.info("UpdateItem: no item with id {}", request.getId());
        responseObserver.onError(Status.NOT_FOUND
            .withDescription("item with id " + request.getId() + " not found")
            .asRuntimeException());
        return;
      }

      responseObserver.onNext(toProto(updated.get()));
      LOG.info("UpdateItem: updated {}", updated.get());
      responseObserver.onCompleted();
    }
    catch (Exception e)
    {
      LOG.error("UpdateItem failed", e);
      responseObserver.onError(Status.INTERNAL
          .withDescription("could not update item: " + e.getMessage())
          .withCause(e)
          .asRuntimeException());
    }
  }

  @Override
  public void setItemGone(SetItemGoneRequest request, StreamObserver<ItemMessage> responseObserver)
  {
    try
    {
      Optional<Item> updated = itemService.setGone(request.getId(), request.getGone());
      if (updated.isEmpty())
      {
        responseObserver.onError(Status.NOT_FOUND
            .withDescription("item with id " + request.getId() + " not found")
            .asRuntimeException());
        return;
      }

      responseObserver.onNext(toProto(updated.get()));
      LOG.info("SetItemGone: item {} gone={}", request.getId(), request.getGone());
      responseObserver.onCompleted();
    }
    catch (Exception e)
    {
      LOG.error("SetItemGone failed", e);
      responseObserver.onError(Status.INTERNAL
          .withDescription("could not update item: " + e.getMessage())
          .withCause(e)
          .asRuntimeException());
    }
  }

  @Override
  public void deleteItem(DeleteItemRequest request, StreamObserver<DeleteItemReply> responseObserver)
  {
    try
    {
      if (itemService.getById(request.getId()).isEmpty())
      {
        responseObserver.onError(Status.NOT_FOUND
            .withDescription("item with id " + request.getId() + " not found")
            .asRuntimeException());
        return;
      }

      itemService.delete(request.getId());
      responseObserver.onNext(DeleteItemReply.getDefaultInstance());
      LOG.info("DeleteItem: deleted item {}", request.getId());
      responseObserver.onCompleted();
    }
    catch (Exception e)
    {
      LOG.error("DeleteItem failed", e);
      responseObserver.onError(Status.INTERNAL
          .withDescription("could not delete item: " + e.getMessage())
          .withCause(e)
          .asRuntimeException());
    }
  }

  private static class ItemMapper
  {
    static ItemMessage toProto(Item item, Map<Integer, String> usernames)
    {
      return ItemMessage.newBuilder()
          .setId(item.getId())
          .setName(nullToEmpty(item.getName()))
          .setDescription(nullToEmpty(item.getDescription()))
          .setCategoryId(item.getCategoryId() == null ? 0 : item.getCategoryId())
          .setUploadDate(item.getUploadDate() == null ? "" : item.getUploadDate().toString())
          .setLocation(nullToEmpty(item.getLocation()))
          .setLatitude(item.getLatitude() == null ? 0.0 : item.getLatitude())
          .setLongitude(item.getLongitude() == null ? 0.0 : item.getLongitude())
          .setUploaderId(item.getUploaderId() == null ? 0 : item.getUploaderId())
          .setGoneAt(item.getGoneAt() == null ? "" : item.getGoneAt().toString())
          .setUploaderUsername(item.getUploaderId() == null ? "" : nullToEmpty(usernames.get(item.getUploaderId())))
          .build();
    }

    private static String nullToEmpty(String value)
    {
      return value == null ? "" : value;
    }
  }
}