import {
  createOptionsStore,
  PageableOptions,
} from 'Helpers/Hooks/useOptionsStore';
import translate from 'Utilities/String/translate';

export type BrowseOptions = PageableOptions;

const { useOptions, useOption, setOptions, setOption, setSort } =
  createOptionsStore<BrowseOptions>('browse_options', (): BrowseOptions => {
    return {
      pageSize: 50,
      selectedFilterKey: 'all',
      sortKey: 'publishDate',
      sortDirection: 'descending',
      columns: [
        {
          name: 'protocol',
          label: () => translate('Protocol'),
          isSortable: true,
          isVisible: true,
        },
        {
          name: 'title',
          label: () => translate('ReleaseTitle'),
          isSortable: true,
          isVisible: true,
        },
        {
          name: 'indexer',
          label: () => translate('Indexer'),
          isSortable: true,
          isVisible: true,
        },
        {
          name: 'quality',
          label: () => translate('Quality'),
          isSortable: true,
          isVisible: true,
        },
        {
          name: 'languages',
          label: () => translate('Languages'),
          isSortable: false,
          isVisible: false,
        },
        {
          name: 'size',
          label: () => translate('Size'),
          isSortable: true,
          isVisible: true,
        },
        {
          name: 'age',
          label: () => translate('Age'),
          isSortable: true,
          isVisible: true,
        },
        {
          name: 'peers',
          label: () => translate('Peers'),
          isSortable: true,
          isVisible: true,
        },
        {
          name: 'publishDate',
          label: () => translate('PublishDate'),
          isSortable: true,
          isVisible: false,
        },
        {
          name: 'rejections',
          label: '',
          columnLabel: () => translate('Rejections'),
          isSortable: false,
          isVisible: true,
          isModifiable: 'onlyPosition',
        },
        {
          name: 'actions',
          label: '',
          columnLabel: () => translate('Actions'),
          isSortable: false,
          isVisible: true,
          isModifiable: 'onlyPosition',
        },
      ],
    };
  });

export const useBrowseOptions = useOptions;
export const useBrowseOption = useOption;
export const setBrowseOptions = setOptions;
export const setBrowseOption = setOption;
export const setBrowseSort = setSort;
