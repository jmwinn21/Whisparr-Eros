import { keepPreviousData, useQueryClient } from '@tanstack/react-query';
import { useCallback, useMemo, useState } from 'react';
import { Filter } from 'Filters/Filter';
import usePage from 'Helpers/Hooks/usePage';
import usePagedApiQuery from 'Helpers/Hooks/usePagedApiQuery';
import Release from 'typings/Release';
import fetchJson from 'Utilities/Fetch/fetchJson';
import getQueryPath from 'Utilities/Fetch/getQueryPath';
import getQueryString from 'Utilities/Fetch/getQueryString';
import findSelectedFilters from 'Utilities/Filter/findSelectedFilters';
import translate from 'Utilities/String/translate';
import { useBrowseOptions } from './browseOptionsStore';

export const BROWSE_RELEASES_PATH = '/release/browse';

export const FILTERS: Filter[] = [
  {
    key: 'all',
    label: () => translate('All'),
    filters: [],
  },
  {
    key: 'usenet',
    label: () => translate('Usenet'),
    filters: [{ key: 'protocol', type: 'equal', value: 'usenet' }],
  },
  {
    key: 'torrent',
    label: () => translate('Torrent'),
    filters: [{ key: 'protocol', type: 'equal', value: 'torrent' }],
  },
];

const useBrowseReleases = () => {
  const queryClient = useQueryClient();
  const { page, goToPage } = usePage('browse');
  const { pageSize, selectedFilterKey, sortKey, sortDirection } =
    useBrowseOptions();

  const [isRefreshing, setIsRefreshing] = useState(false);

  const filters = useMemo(() => {
    return findSelectedFilters(selectedFilterKey, FILTERS);
  }, [selectedFilterKey]);

  const { refetch, ...query } = usePagedApiQuery<Release>({
    path: BROWSE_RELEASES_PATH,
    page,
    pageSize,
    filters,
    sortKey,
    sortDirection,
    queryOptions: {
      placeholderData: keepPreviousData,
      refetchOnWindowFocus: false,
      retry: false,
    },
  });

  // The API caches an RSS pull for a few minutes, so a plain refetch can hand
  // back the same data. `forceRefresh` makes the backend query the indexers
  // again, then the invalidated queries pick the fresh page up.
  const refresh = useCallback(async () => {
    setIsRefreshing(true);

    try {
      await fetchJson({
        path:
          getQueryPath(BROWSE_RELEASES_PATH) +
          getQueryString({ forceRefresh: true }),
        headers: {
          'X-Api-Key': window.Whisparr.apiKey,
          'X-Whisparr-Client': 'Whisparr',
        },
      });
    } finally {
      await queryClient.invalidateQueries({
        queryKey: [BROWSE_RELEASES_PATH],
      });
      setIsRefreshing(false);
    }
  }, [queryClient]);

  return {
    ...query,
    goToPage,
    page,
    refetch,
    refresh,
    isRefreshing,
  };
};

export default useBrowseReleases;
