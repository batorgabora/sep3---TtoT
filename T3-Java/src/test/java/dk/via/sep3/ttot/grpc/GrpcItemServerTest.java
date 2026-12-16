package dk.via.sep3.ttot.grpc;

import dk.via.sep3.ttot.model.Item;
import dk.via.sep3.ttot.model.User;
import dk.via.sep3.ttot.repository.ItemSearchRepository;
import dk.via.sep3.ttot.repository.UserRepository;
import dk.via.sep3.ttot.service.ItemService;
import io.grpc.Status;
import io.grpc.stub.StreamObserver;
import org.junit.jupiter.api.BeforeEach;
import org.junit.jupiter.api.Test;
import org.mockito.ArgumentCaptor;
import org.mockito.Mockito;
import org.springframework.test.util.ReflectionTestUtils;
import ttot.grpc.CreateItemRequest;
import ttot.grpc.DeleteItemReply;
import ttot.grpc.DeleteItemRequest;
import ttot.grpc.GetAllItemsRequest;
import ttot.grpc.GetItemByIdRequest;
import ttot.grpc.GetItemsPageRequest;
import ttot.grpc.ItemList;
import ttot.grpc.ItemMessage;
import ttot.grpc.ItemPage;
import ttot.grpc.SearchUploadersRequest;
import ttot.grpc.SetItemGoneRequest;
import ttot.grpc.UpdateItemRequest;
import ttot.grpc.UploaderList;

import java.time.Instant;
import java.time.LocalDate;
import java.util.List;
import java.util.Optional;

import static org.junit.jupiter.api.Assertions.*;

class GrpcItemServerTest
{
  private ItemService itemService;
  private UserRepository userRepository;
  private GrpcItemServer server;

  @BeforeEach
  void setUp()
  {
    itemService = Mockito.mock(ItemService.class);
    userRepository = Mockito.mock(UserRepository.class);
    server = new GrpcItemServer(itemService, userRepository);

    User victor = new User("victor", "1234");
    ReflectionTestUtils.setField(victor, "id", 7);
    Mockito.when(userRepository.findAllById(Mockito.any())).thenReturn(List.of(victor));
  }

  @Test
  void getAllItemsZero()
  {
    StreamObserver<ItemList> observer = observer();
    Mockito.when(itemService.getAllVisible()).thenReturn(List.of());

    server.getAllItems(GetAllItemsRequest.getDefaultInstance(), observer);

    assertEquals(0, replyFrom(observer).getItemsCount());
    Mockito.verify(userRepository, Mockito.never()).findAllById(Mockito.any());
  }

  @Test
  void getAllItemsOne()
  {
    StreamObserver<ItemList> observer = observer();
    Mockito.when(itemService.getAllVisible()).thenReturn(List.of(item(1, "chair")));

    server.getAllItems(GetAllItemsRequest.getDefaultInstance(), observer);

    ItemMessage sent = replyFrom(observer).getItems(0);
    assertEquals(1, sent.getId());
    assertEquals("chair", sent.getName());
    assertEquals("2026-11-02", sent.getUploadDate());
    assertEquals(55.86, sent.getLatitude());
    assertEquals(9.85, sent.getLongitude());
    assertEquals("victor", sent.getUploaderUsername());
  }

  @Test
  void getAllItemsManyKeepsTheOrder()
  {
    StreamObserver<ItemList> observer = observer();
    Mockito.when(itemService.getAllVisible())
        .thenReturn(List.of(item(1, "chair"), item(2, "lamp"), item(3, "book")));

    server.getAllItems(GetAllItemsRequest.getDefaultInstance(), observer);

    List<String> names = replyFrom(observer).getItemsList().stream().map(ItemMessage::getName).toList();
    assertEquals(List.of("chair", "lamp", "book"), names);
  }

  @Test
  void getAllItemsBoundaryNullFieldsBecomeEmpty()
  {
    StreamObserver<ItemList> observer = observer();
    Item empty = new Item(null, null, null, null, null, null, null, null);
    ReflectionTestUtils.setField(empty, "id", 1);
    Mockito.when(itemService.getAllVisible()).thenReturn(List.of(empty));

    server.getAllItems(GetAllItemsRequest.getDefaultInstance(), observer);

    assertEquals(ItemMessage.newBuilder().setId(1).build(), replyFrom(observer).getItems(0));
  }

  @Test
  void getAllItemsException()
  {
    StreamObserver<ItemList> observer = observer();
    Mockito.when(itemService.getAllVisible()).thenThrow(new IllegalStateException("no database"));

    server.getAllItems(GetAllItemsRequest.getDefaultInstance(), observer);

    assertEquals(Status.Code.INTERNAL, errorFrom(observer));
  }

  @Test
  void getItemsPageZeroMeansNoFilter()
  {
    StreamObserver<ItemPage> observer = observer();
    pageReturns(0);

    server.getItemsPage(GetItemsPageRequest.getDefaultInstance(), observer);

    assertEquals(0, replyFrom(observer).getTotalCount());
    ItemSearchRepository.Filter filter = usedFilter();
    assertNull(filter.dateFrom());
    assertNull(filter.dateTo());
    assertNull(filter.categoryId());
    assertNull(filter.uploaderId());
    assertNull(filter.nearLat());
    assertNull(filter.nearLng());
    assertNull(filter.radiusKm());
  }

  @Test
  void getItemsPageOne()
  {
    StreamObserver<ItemPage> observer = observer();
    pageReturns(1, item(1, "chair"));

    server.getItemsPage(GetItemsPageRequest.newBuilder().setPage(1).setPageSize(15).build(), observer);

    ItemPage reply = replyFrom(observer);
    assertEquals(1, reply.getTotalCount());
    assertEquals("chair", reply.getItems(0).getName());
  }

  @Test
  void getItemsPageManyAllFiltersAreUsed()
  {
    StreamObserver<ItemPage> observer = observer();
    pageReturns(40, item(1, "chair"), item(2, "lamp"));
    GetItemsPageRequest request = GetItemsPageRequest.newBuilder()
        .setPage(2).setPageSize(2).setSearch("old").setSort("closest")
        .setDateFrom("2026-11-01").setDateTo("2026-11-30")
        .setCategoryId(3).setUploaderId(7)
        .setHasNear(true).setNearLat(55.86).setNearLng(9.85).setRadiusKm(10)
        .build();

    server.getItemsPage(request, observer);

    ItemPage reply = replyFrom(observer);
    assertEquals(2, reply.getItemsCount());
    assertEquals(40, reply.getTotalCount());
    ItemSearchRepository.Filter expected = new ItemSearchRepository.Filter("old",
        LocalDate.of(2026, 11, 1), LocalDate.of(2026, 11, 30), 3, 7, 55.86, 9.85, 10.0, "closest", null);
    assertEquals(expected, usedFilter());
    Mockito.verify(itemService).getPage(Mockito.any(), Mockito.eq(2), Mockito.eq(2));
  }

  @Test
  void getItemsPageBoundaryRadiusWithoutLocationIsIgnored()
  {
    StreamObserver<ItemPage> observer = observer();
    pageReturns(0);

    server.getItemsPage(GetItemsPageRequest.newBuilder().setHasNear(false).setRadiusKm(10).build(), observer);

    assertNull(usedFilter().radiusKm());
  }

  @Test
  void getItemsPageBoundaryLocationZeroZeroIsARealPlace()
  {
    StreamObserver<ItemPage> observer = observer();
    pageReturns(0);

    server.getItemsPage(GetItemsPageRequest.newBuilder().setHasNear(true).build(), observer);

    ItemSearchRepository.Filter filter = usedFilter();
    assertEquals(0.0, filter.nearLat());
    assertEquals(0.0, filter.nearLng());
  }

  @Test
  void getItemsPageExceptionBadDate()
  {
    StreamObserver<ItemPage> observer = observer();

    server.getItemsPage(GetItemsPageRequest.newBuilder().setDateFrom("2026-02-30").build(), observer);

    assertEquals(Status.Code.INVALID_ARGUMENT, errorFrom(observer));
    Mockito.verify(itemService, Mockito.never()).getPage(Mockito.any(), Mockito.anyInt(), Mockito.anyInt());
  }

  @Test
  void getItemsPageExceptionDatabaseDown()
  {
    StreamObserver<ItemPage> observer = observer();
    Mockito.when(itemService.getPage(Mockito.any(), Mockito.anyInt(), Mockito.anyInt()))
        .thenThrow(new IllegalStateException("no database"));

    server.getItemsPage(GetItemsPageRequest.getDefaultInstance(), observer);

    assertEquals(Status.Code.INTERNAL, errorFrom(observer));
  }

  @Test
  void getItemByIdZero()
  {
    StreamObserver<ItemMessage> observer = observer();
    Mockito.when(itemService.getById(1)).thenReturn(Optional.empty());

    server.getItemById(GetItemByIdRequest.newBuilder().setId(1).build(), observer);

    assertEquals(Status.Code.NOT_FOUND, errorFrom(observer));
  }

  @Test
  void getItemByIdOne()
  {
    StreamObserver<ItemMessage> observer = observer();
    Mockito.when(itemService.getById(1)).thenReturn(Optional.of(item(1, "chair")));

    server.getItemById(GetItemByIdRequest.newBuilder().setId(1).build(), observer);

    assertEquals("chair", replyFrom(observer).getName());
  }

  @Test
  void getItemByIdException()
  {
    StreamObserver<ItemMessage> observer = observer();
    Mockito.when(itemService.getById(1)).thenThrow(new IllegalStateException("no database"));

    server.getItemById(GetItemByIdRequest.newBuilder().setId(1).build(), observer);

    assertEquals(Status.Code.INTERNAL, errorFrom(observer));
  }

  @Test
  void searchUploadersZeroLimitBecomesEight()
  {
    StreamObserver<UploaderList> observer = observer();
    Mockito.when(itemService.searchUploaders("vic", 8)).thenReturn(List.of());

    server.searchUploaders(SearchUploadersRequest.newBuilder().setQuery("vic").build(), observer);

    assertEquals(0, replyFrom(observer).getUploadersCount());
    Mockito.verify(itemService).searchUploaders("vic", 8);
  }

  @Test
  void searchUploadersOne()
  {
    StreamObserver<UploaderList> observer = observer();
    Mockito.when(itemService.searchUploaders("vic", 1))
        .thenReturn(List.of(new ItemSearchRepository.UploaderSummary(7, "victor", 3)));

    server.searchUploaders(SearchUploadersRequest.newBuilder().setQuery("vic").setLimit(1).build(), observer);

    UploaderList reply = replyFrom(observer);
    assertEquals(7, reply.getUploaders(0).getId());
    assertEquals("victor", reply.getUploaders(0).getUsername());
    assertEquals(3, reply.getUploaders(0).getItemCount());
  }

  @Test
  void searchUploadersException()
  {
    StreamObserver<UploaderList> observer = observer();
    Mockito.when(itemService.searchUploaders(Mockito.any(), Mockito.anyInt()))
        .thenThrow(new IllegalStateException("no database"));

    server.searchUploaders(SearchUploadersRequest.getDefaultInstance(), observer);

    assertEquals(Status.Code.INTERNAL, errorFrom(observer));
  }

  @Test
  void createItemOne()
  {
    StreamObserver<ItemMessage> observer = observer();
    Mockito.when(itemService.save(Mockito.any())).thenReturn(item(1, "chair"));
    CreateItemRequest request = CreateItemRequest.newBuilder()
        .setName("chair").setDescription("old but fine").setCategoryId(1).setLocation("Horsens")
        .setLatitude(55.86).setLongitude(9.85).setUploaderId(7).build();

    server.createItem(request, observer);

    assertEquals(1, replyFrom(observer).getId());
    ArgumentCaptor<Item> saved = ArgumentCaptor.forClass(Item.class);
    Mockito.verify(itemService).save(saved.capture());
    assertEquals("chair", saved.getValue().getName());
    assertEquals("old but fine", saved.getValue().getDescription());
    assertEquals(1, saved.getValue().getCategoryId());
    assertEquals("Horsens", saved.getValue().getLocation());
    assertEquals(55.86, saved.getValue().getLatitude());
    assertEquals(9.85, saved.getValue().getLongitude());
    assertEquals(7, saved.getValue().getUploaderId());
  }

  @Test
  void createItemException()
  {
    StreamObserver<ItemMessage> observer = observer();
    Mockito.when(itemService.save(Mockito.any())).thenThrow(new IllegalStateException("no database"));

    server.createItem(CreateItemRequest.getDefaultInstance(), observer);

    assertEquals(Status.Code.INTERNAL, errorFrom(observer));
  }

  @Test
  void updateItemZero()
  {
    StreamObserver<ItemMessage> observer = observer();
    Mockito.when(itemService.update(1, "", "", 0, "", 0.0, 0.0)).thenReturn(Optional.empty());

    server.updateItem(UpdateItemRequest.newBuilder().setId(1).build(), observer);

    assertEquals(Status.Code.NOT_FOUND, errorFrom(observer));
  }

  @Test
  void updateItemOne()
  {
    StreamObserver<ItemMessage> observer = observer();
    Mockito.when(itemService.update(1, "table", "oak", 2, "Aarhus", 56.15, 10.2))
        .thenReturn(Optional.of(item(1, "table")));
    UpdateItemRequest request = UpdateItemRequest.newBuilder()
        .setId(1).setName("table").setDescription("oak").setCategoryId(2).setLocation("Aarhus")
        .setLatitude(56.15).setLongitude(10.2).build();

    server.updateItem(request, observer);

    assertEquals("table", replyFrom(observer).getName());
  }

  @Test
  void updateItemException()
  {
    StreamObserver<ItemMessage> observer = observer();
    Mockito.when(itemService.update(1, "", "", 0, "", 0.0, 0.0)).thenThrow(new IllegalStateException("no database"));

    server.updateItem(UpdateItemRequest.newBuilder().setId(1).build(), observer);

    assertEquals(Status.Code.INTERNAL, errorFrom(observer));
  }

  @Test
  void setItemGoneZero()
  {
    StreamObserver<ItemMessage> observer = observer();
    Mockito.when(itemService.setGone(1, true)).thenReturn(Optional.empty());

    server.setItemGone(SetItemGoneRequest.newBuilder().setId(1).setGone(true).build(), observer);

    assertEquals(Status.Code.NOT_FOUND, errorFrom(observer));
  }

  @Test
  void setItemGoneOne()
  {
    StreamObserver<ItemMessage> observer = observer();
    Item chair = item(1, "chair");
    chair.setGoneAt(Instant.parse("2026-12-01T10:00:00Z"));
    Mockito.when(itemService.setGone(1, true)).thenReturn(Optional.of(chair));

    server.setItemGone(SetItemGoneRequest.newBuilder().setId(1).setGone(true).build(), observer);

    assertEquals("2026-12-01T10:00:00Z", replyFrom(observer).getGoneAt());
  }

  @Test
  void setItemGoneException()
  {
    StreamObserver<ItemMessage> observer = observer();
    Mockito.when(itemService.setGone(1, true)).thenThrow(new IllegalStateException("no database"));

    server.setItemGone(SetItemGoneRequest.newBuilder().setId(1).setGone(true).build(), observer);

    assertEquals(Status.Code.INTERNAL, errorFrom(observer));
  }

  @Test
  void deleteItemZero()
  {
    StreamObserver<DeleteItemReply> observer = observer();
    Mockito.when(itemService.getById(1)).thenReturn(Optional.empty());

    server.deleteItem(DeleteItemRequest.newBuilder().setId(1).build(), observer);

    assertEquals(Status.Code.NOT_FOUND, errorFrom(observer));
    Mockito.verify(itemService, Mockito.never()).delete(Mockito.anyInt());
  }

  @Test
  void deleteItemOne()
  {
    StreamObserver<DeleteItemReply> observer = observer();
    Mockito.when(itemService.getById(1)).thenReturn(Optional.of(item(1, "chair")));

    server.deleteItem(DeleteItemRequest.newBuilder().setId(1).build(), observer);

    assertNotNull(replyFrom(observer));
    Mockito.verify(itemService).delete(1);
  }

  @Test
  void deleteItemException()
  {
    StreamObserver<DeleteItemReply> observer = observer();
    Mockito.when(itemService.getById(1)).thenReturn(Optional.of(item(1, "chair")));
    Mockito.doThrow(new IllegalStateException("no database")).when(itemService).delete(1);

    server.deleteItem(DeleteItemRequest.newBuilder().setId(1).build(), observer);

    assertEquals(Status.Code.INTERNAL, errorFrom(observer));
  }

  private static Item item(int id, String name)
  {
    Item item = new Item(name, "old but fine", 1, LocalDate.of(2026, 11, 2), "Horsens", 55.86, 9.85, 7);
    ReflectionTestUtils.setField(item, "id", id);
    return item;
  }

  private void pageReturns(long totalCount, Item... items)
  {
    Mockito.when(itemService.getPage(Mockito.any(), Mockito.anyInt(), Mockito.anyInt()))
        .thenReturn(new ItemSearchRepository.PageResult(List.of(items), totalCount));
  }

  private ItemSearchRepository.Filter usedFilter()
  {
    ArgumentCaptor<ItemSearchRepository.Filter> filter = ArgumentCaptor.forClass(ItemSearchRepository.Filter.class);
    Mockito.verify(itemService).getPage(filter.capture(), Mockito.anyInt(), Mockito.anyInt());
    return filter.getValue();
  }

  @SuppressWarnings("unchecked")
  private static <T> StreamObserver<T> observer()
  {
    return Mockito.mock(StreamObserver.class);
  }

  @SuppressWarnings("unchecked")
  private static <T> T replyFrom(StreamObserver<T> observer)
  {
    ArgumentCaptor<Object> reply = ArgumentCaptor.forClass(Object.class);
    Mockito.verify(observer).onNext((T) reply.capture());
    Mockito.verify(observer).onCompleted();
    Mockito.verify(observer, Mockito.never()).onError(Mockito.any());
    return (T) reply.getValue();
  }

  private static Status.Code errorFrom(StreamObserver<?> observer)
  {
    ArgumentCaptor<Throwable> error = ArgumentCaptor.forClass(Throwable.class);
    Mockito.verify(observer).onError(error.capture());
    Mockito.verify(observer, Mockito.never()).onNext(Mockito.any());
    Mockito.verify(observer, Mockito.never()).onCompleted();
    return Status.fromThrowable(error.getValue()).getCode();
  }
}
