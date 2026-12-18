// Copyright (C) Scott Kupec. All rights reserved.

using System;
using Avalonia.Controls;

namespace HelloWorkspace.Controls
{
    /// <summary>
    /// A control that displays workspace events as a scrolling log,
    /// automatically keeping the most recent line in view.
    /// </summary>
    public partial class EventLogControl : UserControl
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="EventLogControl"/> class.
        /// </summary>
        public EventLogControl()
        {
            this.InitializeComponent();
            this.LogList.Items.CollectionChanged += (sender, e) =>
            {
                if (this.LogList.Items.Count > 0 && this.LogList.Items[^1] is Object last)
                {
                    this.LogList.ScrollIntoView(last);
                }
            };
        }
    }
}
