using Microsoft.UI.Xaml.Data;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Runtime.InteropServices.WindowsRuntime;
using Windows.Foundation;

namespace Daisy;

public sealed class IncrementalServerCollection : ObservableCollection<ServerItem>, ISupportIncrementalLoading
{
    private List<ServerItem> _source = new();
    private readonly int _pageSize;

    public IncrementalServerCollection(int pageSize) => _pageSize = pageSize;

    public bool HasMoreItems => Count < _source.Count;

    public void Reset(List<ServerItem> source)
    {
        _source = source;
        Items.Clear();
        foreach (var s in source.Take(_pageSize))
            Items.Add(s);
        OnPropertyChanged(new PropertyChangedEventArgs("Count"));
        OnPropertyChanged(new PropertyChangedEventArgs("Item[]"));
        OnCollectionChanged(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Reset));
    }

    public IAsyncOperation<LoadMoreItemsResult> LoadMoreItemsAsync(uint count)
    {
        uint loaded = 0;
        foreach (var item in _source.Skip(Count).Take((int)count))
        {
            Add(item);
            loaded++;
        }
        return Task.FromResult(new LoadMoreItemsResult { Count = loaded }).AsAsyncOperation();
    }
}
