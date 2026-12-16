package dk.via.sep3.ttot.service;

import dk.via.sep3.ttot.model.Item;
import dk.via.sep3.ttot.repository.ItemRepository;
import dk.via.sep3.ttot.repository.ItemSearchRepository;
import org.junit.jupiter.api.BeforeEach;
import org.junit.jupiter.api.Test;
import org.mockito.Mockito;

import java.time.Duration;
import java.time.Instant;
import java.time.LocalDate;
import java.util.List;
import java.util.Optional;

import static org.junit.jupiter.api.Assertions.*;

class ItemServiceTest
{
  private static final Duration HIDE_AFTER = Duration.ofDays(3);

  private ItemRepository itemRepository;
  private ItemSearchRepository itemSearchRepository;
  private ItemService itemService;

  @BeforeEach
  void setUp()
  {
    itemRepository = Mockito.mock(ItemRepository.class);
    itemSearchRepository = Mockito.mock(ItemSearchRepository.class);
    itemService = new ItemService(itemRepository, itemSearchRepository, HIDE_AFTER);

    Mockito.when(itemRepository.save(Mockito.any(Item.class))).thenAnswer(call -> call.getArgument(0));
  }

  @Test
  void getAllVisibleZero()
  {
    Mockito.when(itemRepository.findAllVisible(Mockito.any())).thenReturn(List.of());

    List<Item> result = itemService.getAllVisible();

    assertTrue(result.isEmpty());
  }

  @Test
  void getAllVisibleOne()
  {
    Item chair = item("chair");
    Mockito.when(itemRepository.findAllVisible(Mockito.any())).thenReturn(List.of(chair));

    List<Item> result = itemService.getAllVisible();

    assertEquals(List.of(chair), result);
  }

  @Test
  void getAllVisibleMany()
  {
    List<Item> items = List.of(item("chair"), item("lamp"), item("book"));
    Mockito.when(itemRepository.findAllVisible(Mockito.any())).thenReturn(items);

    List<Item> result = itemService.getAllVisible();

    assertEquals(items, result);
  }

  @Test
  void goneCutoffZero()
  {
    ItemService hidesAtOnce = new ItemService(itemRepository, itemSearchRepository, Duration.ZERO);
    Instant before = Instant.now();

    Instant cutoff = hidesAtOnce.goneCutoff();

    assertBetween(before, cutoff, Instant.now());
  }

  @Test
  void goneCutoffMany()
  {
    Instant before = Instant.now();

    Instant cutoff = itemService.goneCutoff();

    assertBetween(before.minus(HIDE_AFTER), cutoff, Instant.now().minus(HIDE_AFTER));
  }

  @Test
  void setGoneZero()
  {
    Mockito.when(itemRepository.findById(1)).thenReturn(Optional.empty());

    Optional<Item> result = itemService.setGone(1, true);

    assertTrue(result.isEmpty());
    Mockito.verify(itemRepository, Mockito.never()).save(Mockito.any());
  }

  @Test
  void setGoneOne()
  {
    Item chair = item("chair");
    Mockito.when(itemRepository.findById(1)).thenReturn(Optional.of(chair));
    Instant before = Instant.now();

    Optional<Item> result = itemService.setGone(1, true);

    assertBetween(before, result.orElseThrow().getGoneAt(), Instant.now());
    Mockito.verify(itemRepository).save(chair);
  }

  @Test
  void setGoneMany()
  {
    Item chair = item("chair");
    Mockito.when(itemRepository.findById(1)).thenReturn(Optional.of(chair));

    itemService.setGone(1, true);
    itemService.setGone(1, false);
    assertNull(chair.getGoneAt());

    itemService.setGone(1, true);
    assertNotNull(chair.getGoneAt());
  }

  @Test
  void setGoneBoundaryAlreadyGoneKeepsFirstTime()
  {
    Instant firstTime = Instant.parse("2026-12-01T10:00:00Z");
    Item chair = item("chair");
    chair.setGoneAt(firstTime);
    Mockito.when(itemRepository.findById(1)).thenReturn(Optional.of(chair));

    itemService.setGone(1, true);

    assertEquals(firstTime, chair.getGoneAt());
  }

  @Test
  void setGoneBoundaryNotGoneStaysNotGone()
  {
    Item chair = item("chair");
    Mockito.when(itemRepository.findById(1)).thenReturn(Optional.of(chair));

    itemService.setGone(1, false);

    assertNull(chair.getGoneAt());
  }

  @Test
  void getPageZero()
  {
    itemService.getPage(noFilter(), 0, 0);

    Mockito.verify(itemSearchRepository).findPage(noFilter(), 1, 1);
  }

  @Test
  void getPageOne()
  {
    ItemSearchRepository.PageResult page = new ItemSearchRepository.PageResult(List.of(item("chair")), 1);
    Mockito.when(itemSearchRepository.findPage(noFilter(), 1, 1)).thenReturn(page);

    assertSame(page, itemService.getPage(noFilter(), 1, 1));
  }

  @Test
  void getPageMany()
  {
    itemService.getPage(noFilter(), 4, 15);

    Mockito.verify(itemSearchRepository).findPage(noFilter(), 4, 15);
  }

  @Test
  void getPageBoundaryLowerPage()
  {
    itemService.getPage(noFilter(), -1, 15);

    Mockito.verify(itemSearchRepository).findPage(noFilter(), 1, 15);
  }

  @Test
  void getPageBoundaryUpperPageSize()
  {
    itemService.getPage(noFilter(), 1, 99);
    itemService.getPage(noFilter(), 2, 100);
    itemService.getPage(noFilter(), 3, 101);

    Mockito.verify(itemSearchRepository).findPage(noFilter(), 1, 99);
    Mockito.verify(itemSearchRepository).findPage(noFilter(), 2, 100);
    Mockito.verify(itemSearchRepository).findPage(noFilter(), 3, 100);
  }

  @Test
  void searchUploadersZero()
  {
    Mockito.when(itemSearchRepository.searchUploaders(Mockito.eq("nobody"), Mockito.eq(8), Mockito.any()))
        .thenReturn(List.of());

    assertTrue(itemService.searchUploaders("nobody", 8).isEmpty());
  }

  @Test
  void searchUploadersOne()
  {
    List<ItemSearchRepository.UploaderSummary> found =
        List.of(new ItemSearchRepository.UploaderSummary(1, "victor", 2));
    Mockito.when(itemSearchRepository.searchUploaders(Mockito.eq("vic"), Mockito.eq(8), Mockito.any()))
        .thenReturn(found);

    assertEquals(found, itemService.searchUploaders("vic", 8));
  }

  @Test
  void searchUploadersBoundaryLowerLimit()
  {
    itemService.searchUploaders("zero", 0);
    itemService.searchUploaders("one", 1);

    Mockito.verify(itemSearchRepository).searchUploaders(Mockito.eq("zero"), Mockito.eq(1), Mockito.any());
    Mockito.verify(itemSearchRepository).searchUploaders(Mockito.eq("one"), Mockito.eq(1), Mockito.any());
  }

  @Test
  void searchUploadersBoundaryUpperLimit()
  {
    itemService.searchUploaders("fifty", 50);
    itemService.searchUploaders("over", 51);

    Mockito.verify(itemSearchRepository).searchUploaders(Mockito.eq("fifty"), Mockito.eq(50), Mockito.any());
    Mockito.verify(itemSearchRepository).searchUploaders(Mockito.eq("over"), Mockito.eq(50), Mockito.any());
  }

  @Test
  void getByIdZero()
  {
    Mockito.when(itemRepository.findById(1)).thenReturn(Optional.empty());

    assertTrue(itemService.getById(1).isEmpty());
  }

  @Test
  void getByIdOne()
  {
    Item chair = item("chair");
    Mockito.when(itemRepository.findById(1)).thenReturn(Optional.of(chair));

    assertSame(chair, itemService.getById(1).orElseThrow());
  }

  @Test
  void saveZeroNoUploadDateGetsToday()
  {
    Item chair = item("chair");
    LocalDate before = LocalDate.now();

    Item saved = itemService.save(chair);

    assertFalse(saved.getUploadDate().isBefore(before));
    assertFalse(saved.getUploadDate().isAfter(LocalDate.now()));
  }

  @Test
  void saveOneKeepsItsUploadDate()
  {
    LocalDate date = LocalDate.of(2026, 11, 2);
    Item chair = item("chair");
    chair.setUploadDate(date);

    Item saved = itemService.save(chair);

    assertEquals(date, saved.getUploadDate());
    Mockito.verify(itemRepository).save(chair);
  }

  @Test
  void saveExceptionFromRepositoryIsPassedOn()
  {
    Mockito.when(itemRepository.save(Mockito.any(Item.class))).thenThrow(new IllegalStateException("no database"));

    assertThrows(IllegalStateException.class, () -> itemService.save(item("chair")));
  }

  @Test
  void updateZero()
  {
    Mockito.when(itemRepository.findById(1)).thenReturn(Optional.empty());

    Optional<Item> result = itemService.update(1, "table", "", 1, "", 0.0, 0.0);

    assertTrue(result.isEmpty());
    Mockito.verify(itemRepository, Mockito.never()).save(Mockito.any());
  }

  @Test
  void updateOneChangesEveryEditableField()
  {
    Mockito.when(itemRepository.findById(1)).thenReturn(Optional.of(item("chair")));

    Item updated = itemService.update(1, "table", "oak", 2, "Aarhus", 56.15, 10.2).orElseThrow();

    assertEquals("table", updated.getName());
    assertEquals("oak", updated.getDescription());
    assertEquals(2, updated.getCategoryId());
    assertEquals("Aarhus", updated.getLocation());
    assertEquals(56.15, updated.getLatitude());
    assertEquals(10.2, updated.getLongitude());
  }

  @Test
  void updateOneLeavesTheOtherFieldsAlone()
  {
    LocalDate date = LocalDate.of(2026, 11, 2);
    Item chair = item("chair");
    chair.setUploadDate(date);
    Mockito.when(itemRepository.findById(1)).thenReturn(Optional.of(chair));

    Item updated = itemService.update(1, "table", "oak", 2, "Aarhus", 56.15, 10.2).orElseThrow();

    assertEquals(7, updated.getUploaderId());
    assertEquals(date, updated.getUploadDate());
  }

  @Test
  void updateManyLastOneWins()
  {
    Item chair = item("chair");
    Mockito.when(itemRepository.findById(1)).thenReturn(Optional.of(chair));

    itemService.update(1, "table", "", 1, "", 0.0, 0.0);
    itemService.update(1, "sofa", "", 1, "", 0.0, 0.0);

    assertEquals("sofa", chair.getName());
    Mockito.verify(itemRepository, Mockito.times(2)).save(chair);
  }

  @Test
  void deleteOne()
  {
    itemService.delete(5);

    Mockito.verify(itemRepository).deleteById(5);
  }

  private static Item item(String name)
  {
    return new Item(name, "old but fine", 1, null, "Horsens", 55.86, 9.85, 7);
  }

  private static ItemSearchRepository.Filter noFilter()
  {
    return new ItemSearchRepository.Filter(null, null, null, null, null, null, null, null, null, null);
  }

  private static void assertBetween(Instant from, Instant actual, Instant to)
  {
    assertFalse(actual.isBefore(from), actual + " is before " + from);
    assertFalse(actual.isAfter(to), actual + " is after " + to);
  }
}
