package dk.via.sep3.ttot.repository;

import dk.via.sep3.ttot.model.Item;
import jakarta.persistence.EntityManager;
import jakarta.persistence.PersistenceContext;
import jakarta.persistence.Query;
import org.springframework.stereotype.Repository;

import java.time.Instant;
import java.time.LocalDate;
import java.util.ArrayList;
import java.util.HashMap;
import java.util.List;
import java.util.Map;

@Repository
public class ItemSearchRepository
{
  @PersistenceContext
  private EntityManager entityManager;

  public record Filter(
      String search,
      LocalDate dateFrom,
      LocalDate dateTo,
      Integer categoryId,
      Integer uploaderId,
      Double nearLat,
      Double nearLng,
      Double radiusKm,
      String sort,
      Instant goneCutoff)
  {
    boolean hasNear() { return nearLat != null && nearLng != null; }
  }

  public record PageResult(List<Item> items, long totalCount) { }

  public record UploaderSummary(int id, String username, int itemCount) { }

  private static final String COLUMNS =
      "q.id, q.name, q.description, q.category_id, q.upload_date, q.location, q.latitude, q.longitude, q.uploader_id, q.gone_at";

  private static final String DISTANCE_SQL =
      "CASE WHEN i.latitude IS NULL OR i.longitude IS NULL THEN NULL ELSE "
          + "6371 * 2 * asin(sqrt("
          + "power(sin(radians(i.latitude - :nearLat) / 2), 2) + "
          + "cos(radians(:nearLat)) * cos(radians(i.latitude)) * "
          + "power(sin(radians(i.longitude - :nearLng) / 2), 2))) END";

  @SuppressWarnings("unchecked")
  public PageResult findPage(Filter filter, int page, int pageSize)
  {
    Map<String, Object> params = new HashMap<>();
    List<String> where = new ArrayList<>();

    if (filter.goneCutoff() != null)
    {
      where.add("(q.gone_at IS NULL OR q.gone_at > :goneCutoff)");
      params.put("goneCutoff", filter.goneCutoff());
    }
    if (filter.search() != null && !filter.search().isBlank())
    {
      where.add("(q.name ILIKE :search ESCAPE '\\' OR q.description ILIKE :search ESCAPE '\\' "
          + "OR q.location ILIKE :search ESCAPE '\\')");
      params.put("search", "%" + escapeLike(filter.search().trim()) + "%");
    }
    if (filter.dateFrom() != null)
    {
      where.add("q.upload_date >= :dateFrom");
      params.put("dateFrom", filter.dateFrom());
    }
    if (filter.dateTo() != null)
    {
      where.add("q.upload_date <= :dateTo");
      params.put("dateTo", filter.dateTo());
    }
    if (filter.categoryId() != null)
    {
      where.add("q.category_id = :categoryId");
      params.put("categoryId", filter.categoryId());
    }
    if (filter.uploaderId() != null)
    {
      where.add("q.uploader_id = :uploaderId");
      params.put("uploaderId", filter.uploaderId());
    }

    String distanceColumn = "CAST(NULL AS double precision)";
    if (filter.hasNear())
    {
      distanceColumn = DISTANCE_SQL;
      params.put("nearLat", filter.nearLat());
      params.put("nearLng", filter.nearLng());
      if (filter.radiusKm() != null)
      {
        where.add("q.dist_km IS NOT NULL AND q.dist_km <= :radiusKm");
        params.put("radiusKm", filter.radiusKm());
      }
    }

    String from = " FROM (SELECT i.*, " + distanceColumn + " AS dist_km FROM ttot.item i) q"
        + (where.isEmpty() ? "" : " WHERE " + String.join(" AND ", where));

    String orderBy = switch (filter.sort() == null ? "" : filter.sort())
    {
      case "oldest" -> " ORDER BY q.upload_date ASC, q.id ASC";
      case "name" -> " ORDER BY lower(q.name) ASC, q.id ASC";
      case "closest" -> filter.hasNear()
          ? " ORDER BY q.dist_km ASC NULLS LAST, q.id DESC"
          : " ORDER BY q.upload_date DESC, q.id DESC";
      default -> " ORDER BY q.upload_date DESC, q.id DESC";
    };

    Query countQuery = entityManager.createNativeQuery("SELECT count(*)" + from);
    params.forEach(countQuery::setParameter);
    long total = ((Number) countQuery.getSingleResult()).longValue();

    if (total == 0)
    {
      return new PageResult(List.of(), 0);
    }

    Query pageQuery = entityManager.createNativeQuery(
        "SELECT " + COLUMNS + from + orderBy + " LIMIT :limit OFFSET :offset", Item.class);
    params.forEach(pageQuery::setParameter);
    pageQuery.setParameter("limit", pageSize);
    pageQuery.setParameter("offset", (long) (page - 1) * pageSize);

    return new PageResult((List<Item>) pageQuery.getResultList(), total);
  }

  @SuppressWarnings("unchecked")
  public List<UploaderSummary> searchUploaders(String query, int limit, Instant goneCutoff)
  {
    String q = query == null ? "" : query.trim();

    Query nativeQuery = entityManager.createNativeQuery(
        "SELECT u.id, u.username, count(i.id) AS item_count "
            + "FROM ttot.\"user\" u JOIN ttot.item i ON i.uploader_id = u.id "
            + "WHERE u.username ILIKE :contains ESCAPE '\\' "
            + "AND (i.gone_at IS NULL OR i.gone_at > :goneCutoff) "
            + "GROUP BY u.id, u.username "
            + "ORDER BY (u.username ILIKE :prefix ESCAPE '\\') DESC, lower(u.username) ASC "
            + "LIMIT :limit");
    nativeQuery.setParameter("contains", "%" + escapeLike(q) + "%");
    nativeQuery.setParameter("prefix", escapeLike(q) + "%");
    nativeQuery.setParameter("limit", limit);
    nativeQuery.setParameter("goneCutoff", goneCutoff);

    List<Object[]> rows = nativeQuery.getResultList();
    return rows.stream()
        .map(r -> new UploaderSummary(((Number) r[0]).intValue(), (String) r[1], ((Number) r[2]).intValue()))
        .toList();
  }

  private static String escapeLike(String value)
  {
    return value.replace("\\", "\\\\").replace("%", "\\%").replace("_", "\\_");
  }
}
