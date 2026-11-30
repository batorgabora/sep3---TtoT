///Spring service layer, which sits between the gRPC class and the repository.
package dk.via.sep3.ttot.service;

import dk.via.sep3.ttot.model.Item;
import dk.via.sep3.ttot.repository.ItemRepository;
import org.springframework.stereotype.Service;

import java.time.LocalDate;
import java.util.List;
import java.util.Optional;

@Service
public class ItemService
{
  private final ItemRepository itemRepository;

  public ItemService(ItemRepository itemRepository)
  {
    this.itemRepository = itemRepository;
  }

  public List<Item> getAll()
  {
    return itemRepository.findAllByOrderByIdAsc();
  }

  public Optional<Item> getById(int id)
  {
    return itemRepository.findById(id);
  }

  public Item save(Item item)
  {
    if (item.getUploadDate() == null)
    {
      item.setUploadDate(LocalDate.now());
    }
    return itemRepository.save(item);
  }

  public Optional<Item> update(int id, String name, String description, Integer categoryId,
      String location, Double latitude, Double longitude)
  {
    Optional<Item> found = itemRepository.findById(id);
    if (found.isEmpty())
    {
      return Optional.empty();
    }

    Item item = found.get();
    item.setName(name);
    item.setDescription(description);
    item.setCategoryId(categoryId);
    item.setLocation(location);
    item.setLatitude(latitude);
    item.setLongitude(longitude);

    return Optional.of(itemRepository.save(item));
  }

  public void delete(int id)
  {
    itemRepository.deleteById(id);
  }
}